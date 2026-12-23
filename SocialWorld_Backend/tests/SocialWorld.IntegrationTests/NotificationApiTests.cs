using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SocialWorld.Infrastructure.Identity;
using SocialWorld.Infrastructure.Persistence;
using SocialWorld.Infrastructure.Persistence.Engagement;
using SocialWorld.Infrastructure.Persistence.Follows;
using SocialWorld.Infrastructure.Persistence.Notifications;
using SocialWorld.Infrastructure.Persistence.Posts;
using SocialWorld.Infrastructure.Persistence.Privacy;
using Xunit;

namespace SocialWorld.IntegrationTests;

[Collection(SqlServerCollection.Name)]
public sealed class NotificationApiTests(SqlServerFixture fixture)
{
    [Fact]
    public async Task Notifications_require_an_active_account()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true);
        var user = User();
        user.IsSuspended = true;
        db.Users.Add(user);
        await db.SaveChangesAsync();
        foreach (var caller in new Guid?[] { null, Guid.NewGuid(), user.Id })
            await StatusAsync(client, caller, "/api/notifications", HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Like_and_follow_produce_recipient_only_notifications()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true);
        var author = User();
        var actor = User();
        var stranger = User();
        db.Users.AddRange(author, actor, stranger);
        var post = EngagementApiTests.Post(author.Id);
        db.Posts.Add(post);
        await db.SaveChangesAsync();

        using (var like = ApiTestFactory.AuthorizedRequest(HttpMethod.Put, $"/api/posts/{post.Id}/likes/me",
                   ApiTestFactory.Token(subject: actor.Id.ToString())))
        {
            using var response = await client.SendAsync(like);
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        }
        using (var follow = ApiTestFactory.AuthorizedRequest(HttpMethod.Put, $"/api/follows/{author.Id}",
                   ApiTestFactory.Token(subject: actor.Id.ToString())))
        {
            using var response = await client.SendAsync(follow);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        var page = await GetAsync(client, author.Id, "/api/notifications");
        var kinds = page.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("kind").GetString()).ToArray();
        Assert.Contains("postLike", kinds);
        Assert.Contains("follow", kinds);
        Assert.All(page.GetProperty("items").EnumerateArray(), item =>
            Assert.Equal(actor.Id, item.GetProperty("actor").GetProperty("userId").GetGuid()));

        var strangerPage = await GetAsync(client, stranger.Id, "/api/notifications");
        Assert.Empty(strangerPage.GetProperty("items").EnumerateArray());
        var count = await GetAsync(client, author.Id, "/api/notifications/unread-count");
        Assert.True(count.GetProperty("count").GetInt32() >= 2);
    }

    [Fact]
    public async Task Private_and_blocked_targets_are_filtered_from_lists_and_counts()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true);
        var recipient = User();
        var actor = User();
        db.Users.AddRange(recipient, actor);
        db.UserSettings.Add(new UserSettings { UserId = actor.Id, IsPrivate = true });
        var post = EngagementApiTests.Post(actor.Id);
        db.Posts.Add(post);
        db.Notifications.Add(new Notification
        {
            Id = Guid.NewGuid(),
            RecipientId = recipient.Id,
            ActorId = actor.Id,
            Kind = NotificationKinds.PostLike,
            PostId = post.Id,
            IsRead = false,
            CreatedAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        var page = await GetAsync(client, recipient.Id, "/api/notifications");
        Assert.Empty(page.GetProperty("items").EnumerateArray());
        var count = await GetAsync(client, recipient.Id, "/api/notifications/unread-count");
        Assert.Equal(0, count.GetProperty("count").GetInt32());
    }

    [Fact]
    public async Task Mark_read_and_read_all_update_eligible_rows_only()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true);
        var recipient = User();
        var actor = User();
        db.Users.AddRange(recipient, actor);
        var first = new Notification
        {
            Id = Guid.NewGuid(), RecipientId = recipient.Id, ActorId = actor.Id, Kind = NotificationKinds.Follow,
            IsRead = false, CreatedAtUtc = DateTime.UtcNow.AddMinutes(-2)
        };
        var second = new Notification
        {
            Id = Guid.NewGuid(), RecipientId = recipient.Id, ActorId = actor.Id, Kind = NotificationKinds.Follow,
            IsRead = false, CreatedAtUtc = DateTime.UtcNow.AddMinutes(-1)
        };
        db.Notifications.AddRange(first, second);
        await db.SaveChangesAsync();

        using (var request = ApiTestFactory.AuthorizedRequest(HttpMethod.Put, $"/api/notifications/{first.Id}/read",
                   ApiTestFactory.Token(subject: recipient.Id.ToString())))
        {
            using var response = await client.SendAsync(request);
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        }
        var afterOne = await GetAsync(client, recipient.Id, "/api/notifications/unread-count");
        Assert.Equal(1, afterOne.GetProperty("count").GetInt32());

        using (var request = ApiTestFactory.AuthorizedRequest(HttpMethod.Post, "/api/notifications/read-all",
                   ApiTestFactory.Token(subject: recipient.Id.ToString())))
        {
            using var response = await client.SendAsync(request);
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        }
        var afterAll = await GetAsync(client, recipient.Id, "/api/notifications/unread-count");
        Assert.Equal(0, afterAll.GetProperty("count").GetInt32());
    }

    private ApiTestFactory Factory() => new(fixture.Database(true).ConnectionString);
    private static ApplicationUser User() => EngagementApiTests.User();

    private static async Task<JsonElement> GetAsync(HttpClient client, Guid viewer, string path)
    {
        using var request = ApiTestFactory.AuthorizedRequest(HttpMethod.Get, path, ApiTestFactory.Token(subject: viewer.ToString()));
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task StatusAsync(HttpClient client, Guid? viewer, string path, HttpStatusCode expected)
    {
        using var request = viewer is Guid user
            ? ApiTestFactory.AuthorizedRequest(HttpMethod.Get, path, ApiTestFactory.Token(subject: user.ToString()))
            : new HttpRequestMessage(HttpMethod.Get, path);
        using var response = await client.SendAsync(request);
        Assert.Equal(expected, response.StatusCode);
    }
}
