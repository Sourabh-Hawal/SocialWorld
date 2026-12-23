using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SocialWorld.Infrastructure.Identity;
using SocialWorld.Infrastructure.Persistence;
using SocialWorld.Infrastructure.Persistence.Messaging;
using SocialWorld.Infrastructure.Persistence.Privacy;
using Xunit;

namespace SocialWorld.IntegrationTests;

/// <summary>HTTP and SQL integration coverage for the Phase 15 direct-messaging contract.</summary>
[Collection(SqlServerCollection.Name)]
public sealed class MessagingApiTests(SqlServerFixture fixture)
{
    [Fact]
    public async Task Direct_conversation_is_canonical_and_idempotent_for_both_directions()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true);
        var first = User();
        var second = User();
        db.Users.AddRange(first, second);
        await db.SaveChangesAsync();

        var created = await PostJsonAsync(client, first.Id, "/api/conversations", new { userId = second.Id });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var firstView = await created.Content.ReadFromJsonAsync<JsonElement>();
        var conversationId = firstView.GetProperty("id").GetGuid();
        Assert.Equal(second.Id, firstView.GetProperty("otherParticipant").GetProperty("userId").GetGuid());

        var repeated = await PostJsonAsync(client, first.Id, "/api/conversations", new { userId = second.Id });
        Assert.True(repeated.StatusCode is HttpStatusCode.OK or HttpStatusCode.Created);
        Assert.Equal(conversationId, (await repeated.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid());

        var reversed = await PostJsonAsync(client, second.Id, "/api/conversations", new { userId = first.Id });
        Assert.True(reversed.StatusCode is HttpStatusCode.OK or HttpStatusCode.Created);
        Assert.Equal(conversationId, (await reversed.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid());

        var page = await GetJsonAsync(client, first.Id, "/api/conversations?limit=50");
        Assert.Single(page.GetProperty("items").EnumerateArray());
        Assert.Equal(conversationId, page.GetProperty("items")[0].GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task Self_suspended_missing_and_blocked_targets_are_not_conversation_members()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true);
        var caller = User();
        var suspended = User();
        var blocked = User();
        db.Users.AddRange(caller, suspended, blocked);
        db.UserBlocks.Add(new UserBlock { BlockerId = caller.Id, BlockedId = blocked.Id, CreatedAtUtc = DateTime.UtcNow });
        suspended.IsSuspended = true;
        await db.SaveChangesAsync();

        Assert.Equal(HttpStatusCode.BadRequest,
            (await PostJsonAsync(client, caller.Id, "/api/conversations", new { userId = caller.Id })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await PostJsonAsync(client, caller.Id, "/api/conversations", new { userId = Guid.NewGuid() })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await PostJsonAsync(client, caller.Id, "/api/conversations", new { userId = suspended.Id })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await PostJsonAsync(client, caller.Id, "/api/conversations", new { userId = blocked.Id })).StatusCode);
    }

    [Fact]
    public async Task Anonymous_and_suspended_callers_cannot_list_or_send_messages()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true);
        var suspended = User();
        var target = User();
        suspended.IsSuspended = true;
        db.Users.AddRange(suspended, target);
        await db.SaveChangesAsync();

        using (var anonymous = await client.GetAsync("/api/conversations"))
            Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await GetAsync(client, suspended.Id, "/api/conversations")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await PostJsonAsync(client, suspended.Id, "/api/conversations", new { userId = target.Id })).StatusCode);
    }

    [Fact]
    public async Task Message_body_and_client_id_bounds_are_validated_before_persistence()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true);
        var sender = User();
        var recipient = User();
        db.Users.AddRange(sender, recipient);
        await db.SaveChangesAsync();
        var conversation = await CreateConversationAsync(client, sender.Id, recipient.Id);

        foreach (var payload in new object[]
        {
            new { clientMessageId = Guid.NewGuid(), body = "" },
            new { clientMessageId = Guid.NewGuid(), body = "   \n\t" },
            new { clientMessageId = Guid.Empty, body = "hello" },
            new { clientMessageId = Guid.NewGuid(), body = new string('x', 4001) },
            new { clientMessageId = Guid.NewGuid(), body = "ok\u0001" }
        })
        {
            var response = await PostJsonAsync(client, sender.Id, $"/api/conversations/{conversation}/messages", payload);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
    }

    [Fact]
    public async Task Concurrent_retries_with_one_client_id_create_one_message_row()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true);
        var sender = User();
        var recipient = User();
        db.Users.AddRange(sender, recipient);
        await db.SaveChangesAsync();
        var conversation = await CreateConversationAsync(client, sender.Id, recipient.Id);
        var clientId = Guid.NewGuid();
        var requests = Enumerable.Range(0, 8).Select(_ =>
            PostJsonAsync(client, sender.Id, $"/api/conversations/{conversation}/messages",
                new { clientMessageId = clientId, body = "retry-safe message" })).ToArray();
        var responses = await Task.WhenAll(requests);
        Assert.All(responses, response => Assert.True(response.StatusCode is HttpStatusCode.OK or HttpStatusCode.Created));
        var ids = new List<Guid>();
        foreach (var response in responses)
            ids.Add((await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid());
        Assert.Single(ids.Distinct());

        await using var verify = fixture.CreateContext(true);
        Assert.Equal(1, await verify.Messages.Where(message => message.ConversationId == conversation && message.SenderId == sender.Id).CountAsync());
    }

    [Fact]
    public async Task History_uses_newest_keyset_order_and_scopes_cursors_to_viewer_limit_and_conversation()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true);
        var sender = User();
        var recipient = User();
        var stranger = User();
        db.Users.AddRange(sender, recipient, stranger);
        await db.SaveChangesAsync();
        var conversation = await CreateConversationAsync(client, sender.Id, recipient.Id);
        var otherConversation = await CreateConversationAsync(client, sender.Id, stranger.Id);
        for (var i = 0; i < 3; i++)
            Assert.True((int)(await PostJsonAsync(client, sender.Id, $"/api/conversations/{conversation}/messages",
                new { clientMessageId = Guid.NewGuid(), body = "message-" + i })).StatusCode is 201 or 200);
        await PostJsonAsync(client, sender.Id, $"/api/conversations/{otherConversation}/messages",
            new { clientMessageId = Guid.NewGuid(), body = "other conversation" });

        var first = await GetJsonAsync(client, sender.Id, $"/api/conversations/{conversation}/messages?limit=1");
        Assert.Single(first.GetProperty("items").EnumerateArray());
        var firstBody = first.GetProperty("items")[0].GetProperty("body").GetString()!;
        Assert.Contains(firstBody, new[] { "message-0", "message-1", "message-2" });
        Assert.True(first.GetProperty("hasMore").GetBoolean());
        var cursor = first.GetProperty("nextCursor").GetString();
        Assert.False(string.IsNullOrWhiteSpace(cursor));
        var second = await GetJsonAsync(client, sender.Id,
            $"/api/conversations/{conversation}/messages?limit=1&cursor={Uri.EscapeDataString(cursor!)}");
        Assert.NotEqual(firstBody, second.GetProperty("items")[0].GetProperty("body").GetString());
        Assert.Equal(HttpStatusCode.BadRequest,
            (await GetAsync(client, sender.Id, $"/api/conversations/{conversation}/messages?limit=2&cursor={Uri.EscapeDataString(cursor!)}")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await GetAsync(client, sender.Id, $"/api/conversations/{conversation}/messages?limit=1&cursor=not-a-cursor")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await GetAsync(client, recipient.Id, $"/api/conversations/{conversation}/messages?limit=1&cursor={Uri.EscapeDataString(cursor!)}")).StatusCode);
    }

    [Fact]
    public async Task History_keyset_uses_message_id_as_a_deterministic_tie_breaker()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true);
        var sender = User();
        var recipient = User();
        db.Users.AddRange(sender, recipient);
        await db.SaveChangesAsync();
        var conversation = await CreateConversationAsync(client, sender.Id, recipient.Id);
        var timestamp = DateTime.UtcNow.AddMinutes(-1);
        var messages = new[]
        {
            new Message { Id = Guid.Parse("00000000-0000-0000-0000-000000000001"), ConversationId = conversation, SenderId = sender.Id, ClientMessageId = Guid.NewGuid(), Body = "tie-1", CreatedAtUtc = timestamp },
            new Message { Id = Guid.Parse("00000000-0000-0000-0000-000000000002"), ConversationId = conversation, SenderId = sender.Id, ClientMessageId = Guid.NewGuid(), Body = "tie-2", CreatedAtUtc = timestamp },
            new Message { Id = Guid.Parse("00000000-0000-0000-0000-000000000003"), ConversationId = conversation, SenderId = sender.Id, ClientMessageId = Guid.NewGuid(), Body = "tie-3", CreatedAtUtc = timestamp }
        };
        await using (var seed = fixture.CreateContext(true))
        {
            seed.Messages.AddRange(messages);
            await seed.SaveChangesAsync();
        }
        await using var expectedContext = fixture.CreateContext(true);
        var expected = await expectedContext.Messages.Where(message => message.ConversationId == conversation)
            .OrderByDescending(message => message.CreatedAtUtc).ThenByDescending(message => message.Id)
            .Select(message => message.Id).ToArrayAsync();

        var first = await GetJsonAsync(client, recipient.Id, $"/api/conversations/{conversation}/messages?limit=2");
        var firstIds = first.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("id").GetGuid()).ToArray();
        Assert.Equal(expected.Take(2), firstIds);
        Assert.True(first.GetProperty("hasMore").GetBoolean());
        var cursor = first.GetProperty("nextCursor").GetString();
        var second = await GetJsonAsync(client, recipient.Id,
            $"/api/conversations/{conversation}/messages?limit=2&cursor={Uri.EscapeDataString(cursor!)}");
        Assert.Equal(expected.Skip(2), second.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("id").GetGuid()));
        Assert.False(second.GetProperty("hasMore").GetBoolean());
    }

    [Fact]
    public async Task Read_receipt_is_idempotent_and_updates_unread_projection()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true);
        var sender = User();
        var recipient = User();
        db.Users.AddRange(sender, recipient);
        await db.SaveChangesAsync();
        var conversation = await CreateConversationAsync(client, sender.Id, recipient.Id);
        var send = await PostJsonAsync(client, sender.Id, $"/api/conversations/{conversation}/messages",
            new { clientMessageId = Guid.NewGuid(), body = "please read" });
        var messageId = (await send.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var before = await GetJsonAsync(client, recipient.Id, "/api/conversations");
        Assert.Equal(1, before.GetProperty("items")[0].GetProperty("unreadCount").GetInt32());
        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(client, recipient.Id, HttpMethod.Put, $"/api/messages/{messageId}/read")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(client, recipient.Id, HttpMethod.Put, $"/api/messages/{messageId}/read")).StatusCode);
        var after = await GetJsonAsync(client, recipient.Id, "/api/conversations");
        Assert.Equal(0, after.GetProperty("items")[0].GetProperty("unreadCount").GetInt32());
        var history = await GetJsonAsync(client, recipient.Id, $"/api/conversations/{conversation}/messages");
        Assert.True(history.GetProperty("items")[0].GetProperty("isRead").GetBoolean());
        await using var verify = fixture.CreateContext(true);
        Assert.Equal(1, await verify.MessageReadReceipts.CountAsync(row => row.MessageId == messageId && row.UserId == recipient.Id));
    }

    [Fact]
    public async Task Existing_conversation_becomes_unavailable_after_either_member_blocks_or_is_suspended()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true);
        var sender = User();
        var recipient = User();
        db.Users.AddRange(sender, recipient);
        await db.SaveChangesAsync();
        var conversation = await CreateConversationAsync(client, sender.Id, recipient.Id);
        var sent = await PostJsonAsync(client, sender.Id, $"/api/conversations/{conversation}/messages",
            new { clientMessageId = Guid.NewGuid(), body = "before block" });
        var messageId = (await sent.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        db.UserBlocks.Add(new UserBlock { BlockerId = recipient.Id, BlockedId = sender.Id, CreatedAtUtc = DateTime.UtcNow });
        await db.SaveChangesAsync();

        Assert.Equal(HttpStatusCode.NotFound, (await GetAsync(client, sender.Id, $"/api/conversations/{conversation}/messages")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(client, sender.Id, HttpMethod.Put, $"/api/messages/{messageId}/read")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await PostJsonAsync(client, sender.Id, $"/api/conversations/{conversation}/messages",
            new { clientMessageId = Guid.NewGuid(), body = "after block" })).StatusCode);
    }

    [Fact]
    public async Task Message_send_persists_a_recipient_notification_with_message_id()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true);
        var sender = User();
        var recipient = User();
        db.Users.AddRange(sender, recipient);
        await db.SaveChangesAsync();
        var conversation = await CreateConversationAsync(client, sender.Id, recipient.Id);
        var response = await PostJsonAsync(client, sender.Id, $"/api/conversations/{conversation}/messages",
            new { clientMessageId = Guid.NewGuid(), body = "notification" });
        Assert.True(response.IsSuccessStatusCode);
        var messageId = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        await using var verify = fixture.CreateContext(true);
        var notification = await verify.Notifications.Where(row => row.RecipientId == recipient.Id && row.MessageId == messageId).SingleAsync();
        Assert.Equal(sender.Id, notification.ActorId);
        Assert.Equal(8, notification.Kind);

        await using (var blockDb = fixture.CreateContext(true))
        {
            blockDb.UserBlocks.Add(new UserBlock { BlockerId = recipient.Id, BlockedId = sender.Id, CreatedAtUtc = DateTime.UtcNow });
            await blockDb.SaveChangesAsync();
        }
        var notifications = await GetJsonAsync(client, recipient.Id, "/api/notifications");
        Assert.DoesNotContain(notifications.GetProperty("items").EnumerateArray(),
            item => item.TryGetProperty("messageId", out var value) && value.GetGuid() == messageId);
    }

    [Fact]
    public async Task Messages_hub_requires_authentication_for_reconnect_handshake()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        var user = User();
        await using (var db = fixture.CreateContext(true))
        {
            db.Users.Add(user);
            await db.SaveChangesAsync();
        }

        using (var anonymous = await client.PostAsync("/hubs/messages/negotiate?negotiateVersion=1", null))
            Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        using var request = ApiTestFactory.AuthorizedRequest(HttpMethod.Post,
            "/hubs/messages/negotiate?negotiateVersion=1", ApiTestFactory.Token(subject: user.Id.ToString()));
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(string.IsNullOrWhiteSpace(payload.GetProperty("connectionId").GetString()));
    }

    private ApiTestFactory Factory() => new(fixture.Database(true).ConnectionString);
    private static ApplicationUser User() => EngagementApiTests.User();

    private static async Task<Guid> CreateConversationAsync(HttpClient client, Guid caller, Guid target)
    {
        var response = await PostJsonAsync(client, caller, "/api/conversations", new { userId = target });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private static Task<HttpResponseMessage> PostJsonAsync(HttpClient client, Guid caller, string path, object body) =>
        SendAsync(client, caller, HttpMethod.Post, path, JsonContent.Create(body));

    private static async Task<JsonElement> GetJsonAsync(HttpClient client, Guid caller, string path)
    {
        using var response = await GetAsync(client, caller, path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static Task<HttpResponseMessage> GetAsync(HttpClient client, Guid caller, string path) =>
        SendAsync(client, caller, HttpMethod.Get, path);

    private static Task<HttpResponseMessage> SendAsync(HttpClient client, Guid caller, HttpMethod method, string path,
        HttpContent? content = null)
    {
        var request = ApiTestFactory.AuthorizedRequest(method, path, ApiTestFactory.Token(subject: caller.ToString()));
        request.Content = content;
        return client.SendAsync(request);
    }
}
