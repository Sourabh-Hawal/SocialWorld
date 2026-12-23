using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SocialWorld.Infrastructure.Identity;
using SocialWorld.Infrastructure.Persistence;
using SocialWorld.Infrastructure.Persistence.Follows;
using Xunit;

namespace SocialWorld.IntegrationTests;

[Collection(SqlServerCollection.Name)]
public sealed class PrivacyApiTests(SqlServerFixture fixture)
{
    private static readonly byte[] OnePixelPng = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==");

    [Fact]
    public async Task Block_removes_follows_and_requests_both_ways_and_unblock_does_not_restore_them()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        var alice = await RegisterAndSignInAsync(factory, client, "ba");
        var bob = await RegisterAndSignInAsync(factory, client, "bb");

        using (var follow = await SendAsync(client, HttpMethod.Put, $"/api/follows/{bob.UserId}", alice.Token))
            Assert.Equal(HttpStatusCode.OK, follow.StatusCode);
        using (var makePrivate = await SendAsync(client, HttpMethod.Put, "/api/settings/me/private", alice.Token))
            Assert.Equal(HttpStatusCode.NoContent, makePrivate.StatusCode);
        using (var request = await SendAsync(client, HttpMethod.Put, $"/api/follows/{alice.UserId}", bob.Token))
            Assert.Equal("requested", (await request.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("status").GetString());
        Assert.Equal((1, 0, 0, 1), await CountsAsync(factory, alice.UserId, bob.UserId));

        for (var attempt = 0; attempt < 2; attempt++)
        {
            using var block = await SendAsync(client, HttpMethod.Put, $"/api/blocks/{alice.UserId}", bob.Token);
            Assert.Equal(HttpStatusCode.NoContent, block.StatusCode);
        }

        Assert.Equal((0, 0, 0, 0), await CountsAsync(factory, alice.UserId, bob.UserId));
        Assert.Equal(1, await CountBlocksAsync(factory, bob.UserId, alice.UserId));

        using (var hidden = await SendAsync(client, HttpMethod.Get, "/api/profiles/" + bob.Username, alice.Token))
            await AssertProblemAsync(hidden, 404);
        var blockedView = await ProfileAsync(client, alice.Username, bob.Token);
        Assert.Equal("blocked", blockedView.GetProperty("relationship").GetString());
        Assert.True(blockedView.GetProperty("isRestricted").GetBoolean());
        Assert.Equal(alice.Username, blockedView.GetProperty("username").GetString());
        foreach (var field in new[] { "followerCount", "followingCount", "postCount", "bio", "avatarUrl", "version" })
            Assert.Equal(JsonValueKind.Null, blockedView.GetProperty(field).ValueKind);
        Assert.False((await ProfileAsync(client, bob.Username, null)).GetProperty("isRestricted").GetBoolean());

        using (var followBlocker = await SendAsync(client, HttpMethod.Put, $"/api/follows/{bob.UserId}", alice.Token))
            await AssertProblemAsync(followBlocker, 404);
        using (var followBlocked = await SendAsync(client, HttpMethod.Put, $"/api/follows/{alice.UserId}", bob.Token))
            await AssertProblemAsync(followBlocked, 409);
        using (var list = await SendAsync(client, HttpMethod.Get, $"/api/users/{bob.UserId}/followers", alice.Token))
            await AssertProblemAsync(list, 404);
        using (var ownList = await SendAsync(client, HttpMethod.Get, $"/api/users/{alice.UserId}/following", bob.Token))
            await AssertProblemAsync(ownList, 404);
        Assert.Equal((0, 0, 0, 0), await CountsAsync(factory, alice.UserId, bob.UserId));

        var blocked = await PageAsync(client, "/api/blocks", bob.Token);
        var entry = Assert.Single(blocked.GetProperty("items").EnumerateArray());
        Assert.Equal(alice.UserId, entry.GetProperty("userId").GetGuid());
        Assert.Equal(alice.Username, entry.GetProperty("username").GetString());
        Assert.False(entry.TryGetProperty("email", out _));
        Assert.Empty((await PageAsync(client, "/api/blocks", alice.Token)).GetProperty("items").EnumerateArray());

        using (var self = await SendAsync(client, HttpMethod.Put, $"/api/blocks/{bob.UserId}", bob.Token))
            await AssertProblemAsync(self, 400);
        using (var unknown = await SendAsync(client, HttpMethod.Put, $"/api/blocks/{Guid.NewGuid()}", bob.Token))
            await AssertProblemAsync(unknown, 404);
        using (var selfUnblock = await SendAsync(client, HttpMethod.Delete, $"/api/blocks/{bob.UserId}", bob.Token))
            await AssertProblemAsync(selfUnblock, 400);
        using (var unknownUnblock = await SendAsync(client, HttpMethod.Delete, $"/api/blocks/{Guid.NewGuid()}", bob.Token))
            await AssertProblemAsync(unknownUnblock, 404);
        using (var anonymous = await client.PutAsync($"/api/blocks/{alice.UserId}", null))
            Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        using (var anonymousList = await client.GetAsync("/api/blocks"))
            Assert.Equal(HttpStatusCode.Unauthorized, anonymousList.StatusCode);
        using (var badCursor = await SendAsync(client, HttpMethod.Get, "/api/blocks?cursor=%21%21", bob.Token))
            Assert.Equal(HttpStatusCode.BadRequest, badCursor.StatusCode);

        // The blocked side cannot lift someone else's block.
        using (var notTheirs = await SendAsync(client, HttpMethod.Delete, $"/api/blocks/{bob.UserId}", alice.Token))
            Assert.Equal(HttpStatusCode.NoContent, notTheirs.StatusCode);
        Assert.Equal(1, await CountBlocksAsync(factory, bob.UserId, alice.UserId));

        for (var attempt = 0; attempt < 2; attempt++)
        {
            using var unblock = await SendAsync(client, HttpMethod.Delete, $"/api/blocks/{alice.UserId}", bob.Token);
            Assert.Equal(HttpStatusCode.NoContent, unblock.StatusCode);
        }

        Assert.Equal(0, await CountBlocksAsync(factory, bob.UserId, alice.UserId));
        Assert.Equal((0, 0, 0, 0), await CountsAsync(factory, alice.UserId, bob.UserId));
        Assert.Equal("none", (await ProfileAsync(client, bob.Username, alice.Token)).GetProperty("relationship").GetString());
        using (var refollow = await SendAsync(client, HttpMethod.Put, $"/api/follows/{bob.UserId}", alice.Token))
            Assert.Equal("following", (await refollow.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("status").GetString());
    }

    [Fact]
    public async Task Blocks_hide_accounts_from_each_others_lists_and_media()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        var alice = await RegisterAndSignInAsync(factory, client, "ma");
        var bob = await RegisterAndSignInAsync(factory, client, "mb");
        var carol = await RegisterAndSignInAsync(factory, client, "mc");
        var dave = await RegisterAndSignInAsync(factory, client, "md");

        foreach (var follower in new[] { alice, bob })
        {
            using var follow = await SendAsync(client, HttpMethod.Put, $"/api/follows/{carol.UserId}", follower.Token);
            Assert.Equal(HttpStatusCode.OK, follow.StatusCode);
        }

        using (var follow = await SendAsync(client, HttpMethod.Put, $"/api/follows/{bob.UserId}", carol.Token))
            Assert.Equal(HttpStatusCode.OK, follow.StatusCode);

        using var upload = Authorized(HttpMethod.Post, "/api/profiles/me/avatar", bob.Token);
        upload.Content = ImageContent(OnePixelPng);
        using var uploaded = await client.SendAsync(upload);
        Assert.Equal(HttpStatusCode.OK, uploaded.StatusCode);
        var avatarUrl = (await uploaded.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("avatarUrl").GetString()!;
        Assert.Equal(HttpStatusCode.OK, await MediaStatusAsync(client, avatarUrl, alice.Token));

        using (var block = await SendAsync(client, HttpMethod.Put, $"/api/blocks/{alice.UserId}", bob.Token))
            Assert.Equal(HttpStatusCode.NoContent, block.StatusCode);

        Assert.Equal([alice.UserId], await ListIdsAsync(client, $"/api/users/{carol.UserId}/followers", alice.Token));
        Assert.Equal([bob.UserId], await ListIdsAsync(client, $"/api/users/{carol.UserId}/followers", bob.Token));
        Assert.Equal(2, (await ListIdsAsync(client, $"/api/users/{carol.UserId}/followers", dave.Token)).Length);
        Assert.Equal(2, (await ListIdsAsync(client, $"/api/users/{carol.UserId}/followers", null)).Length);
        Assert.Empty(await ListIdsAsync(client, $"/api/users/{carol.UserId}/following", alice.Token));
        Assert.Equal([bob.UserId], await ListIdsAsync(client, $"/api/users/{carol.UserId}/following", dave.Token));
        Assert.Equal(2, (await ProfileAsync(client, carol.Username, alice.Token)).GetProperty("followerCount").GetInt32());

        Assert.Equal(HttpStatusCode.NotFound, await MediaStatusAsync(client, avatarUrl, alice.Token));
        Assert.Equal(HttpStatusCode.OK, await MediaStatusAsync(client, avatarUrl, dave.Token));
        Assert.Equal(HttpStatusCode.OK, await MediaStatusAsync(client, avatarUrl, bob.Token));

        using (var unblock = await SendAsync(client, HttpMethod.Delete, $"/api/blocks/{alice.UserId}", bob.Token))
            Assert.Equal(HttpStatusCode.NoContent, unblock.StatusCode);
        Assert.Equal(HttpStatusCode.OK, await MediaStatusAsync(client, avatarUrl, alice.Token));
        Assert.Equal(2, (await ListIdsAsync(client, $"/api/users/{carol.UserId}/followers", alice.Token)).Length);

        await SetSuspendedAsync(factory, alice.UserId, true);
        using (var blockSuspended = await SendAsync(client, HttpMethod.Put, $"/api/blocks/{alice.UserId}", bob.Token))
            await AssertProblemAsync(blockSuspended, 404);
    }

    [Fact]
    public async Task Private_profiles_show_only_the_minimal_public_view_to_unapproved_viewers()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        var owner = await RegisterAndSignInAsync(factory, client, "po");
        var viewer = await RegisterAndSignInAsync(factory, client, "pv");

        var version = (await ProfileAsync(client, owner.Username, owner.Token)).GetProperty("version").GetString()!;
        using (var edit = Authorized(HttpMethod.Patch, "/api/profiles/me", owner.Token))
        {
            edit.Headers.TryAddWithoutValidation("If-Match", $"\"{version}\"");
            edit.Content = JsonContent.Create(new
            {
                displayName = "Private Person", bio = "Only for followers", website = "https://example.test", location = "Pune"
            });
            using var edited = await client.SendAsync(edit);
            Assert.Equal(HttpStatusCode.OK, edited.StatusCode);
        }

        using var upload = Authorized(HttpMethod.Post, "/api/profiles/me/avatar", owner.Token);
        upload.Content = ImageContent(OnePixelPng);
        using (var uploaded = await client.SendAsync(upload))
            Assert.Equal(HttpStatusCode.OK, uploaded.StatusCode);
        using (var makePrivate = await SendAsync(client, HttpMethod.Put, "/api/settings/me/private", owner.Token))
            Assert.Equal(HttpStatusCode.NoContent, makePrivate.StatusCode);

        foreach (var token in new[] { null, viewer.Token })
        {
            var minimal = await ProfileAsync(client, owner.Username, token);
            Assert.True(minimal.GetProperty("isRestricted").GetBoolean());
            Assert.True(minimal.GetProperty("isPrivate").GetBoolean());
            Assert.Equal("Private Person", minimal.GetProperty("displayName").GetString());
            foreach (var field in new[] { "bio", "website", "location", "postCount", "followerCount", "followingCount", "version" })
                Assert.Equal(JsonValueKind.Null, minimal.GetProperty(field).ValueKind);
            var avatarUrl = minimal.GetProperty("avatarUrl").GetString();
            Assert.NotNull(avatarUrl);
            Assert.Equal(HttpStatusCode.OK, await MediaStatusAsync(client, avatarUrl!, viewer.Token));
        }

        var own = await ProfileAsync(client, owner.Username, owner.Token);
        Assert.False(own.GetProperty("isRestricted").GetBoolean());
        Assert.Equal("Only for followers", own.GetProperty("bio").GetString());

        using (var request = await SendAsync(client, HttpMethod.Put, $"/api/follows/{owner.UserId}", viewer.Token))
            Assert.Equal(HttpStatusCode.OK, request.StatusCode);
        Assert.True((await ProfileAsync(client, owner.Username, viewer.Token)).GetProperty("isRestricted").GetBoolean());
        var requestId = Assert.Single((await PageAsync(client, "/api/follow-requests", owner.Token))
            .GetProperty("items").EnumerateArray()).GetProperty("id").GetGuid();
        using (var approve = await SendAsync(client, HttpMethod.Post, $"/api/follow-requests/{requestId}/approve", owner.Token))
            Assert.Equal(HttpStatusCode.NoContent, approve.StatusCode);

        var approved = await ProfileAsync(client, owner.Username, viewer.Token);
        Assert.False(approved.GetProperty("isRestricted").GetBoolean());
        Assert.Equal("Only for followers", approved.GetProperty("bio").GetString());
        Assert.Equal(1, approved.GetProperty("followerCount").GetInt32());
        Assert.True((await ProfileAsync(client, owner.Username, null)).GetProperty("isRestricted").GetBoolean());
    }

    [Fact]
    public async Task Settings_resource_requires_a_current_version_and_validates_theme()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        var user = await RegisterAndSignInAsync(factory, client, "st");

        using (var anonymous = await client.GetAsync("/api/settings/me"))
            Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        using var read = await SendAsync(client, HttpMethod.Get, "/api/settings/me", user.Token);
        Assert.Equal(HttpStatusCode.OK, read.StatusCode);
        var settings = await read.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(settings.GetProperty("isPrivate").GetBoolean());
        Assert.Equal("system", settings.GetProperty("theme").GetString());
        var version = settings.GetProperty("version").GetString()!;
        Assert.Equal($"\"{version}\"", read.Headers.ETag!.ToString());

        using (var missing = await PatchAsync(client, user.Token, null, new { theme = "dark" }))
            await AssertProblemAsync(missing, 428);
        using (var garbage = await PatchAsync(client, user.Token, "not base64!", new { theme = "dark" }))
            await AssertProblemAsync(garbage, 412);
        using (var wrong = await PatchAsync(client, user.Token, "AAAAAAAAB9E=", new { theme = "dark" }))
            await AssertProblemAsync(wrong, 412);
        using (var invalid = await PatchAsync(client, user.Token, version, new { theme = "blue" }))
        {
            Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
            Assert.True((await invalid.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors").TryGetProperty("theme", out _));
        }

        using (var empty = await PatchAsync(client, user.Token, version, new { }))
            Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);

        using var dark = await PatchAsync(client, user.Token, version, new { theme = " Dark " });
        Assert.Equal(HttpStatusCode.OK, dark.StatusCode);
        var saved = await dark.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("dark", saved.GetProperty("theme").GetString());
        Assert.False(saved.GetProperty("isPrivate").GetBoolean());
        var next = saved.GetProperty("version").GetString()!;
        Assert.NotEqual(version, next);
        Assert.Equal($"\"{next}\"", dark.Headers.ETag!.ToString());

        using (var replay = await PatchAsync(client, user.Token, version, new { theme = "light" }))
            await AssertProblemAsync(replay, 412);

        using (var makePrivate = await PatchAsync(client, user.Token, next, new { isPrivate = true }))
        {
            Assert.Equal(HttpStatusCode.OK, makePrivate.StatusCode);
            var body = await makePrivate.Content.ReadFromJsonAsync<JsonElement>();
            Assert.True(body.GetProperty("isPrivate").GetBoolean());
            Assert.Equal("dark", body.GetProperty("theme").GetString());
            next = body.GetProperty("version").GetString()!;
        }

        Assert.True((await ProfileAsync(client, user.Username, null)).GetProperty("isPrivate").GetBoolean());
        using (var legacy = await SendAsync(client, HttpMethod.Delete, "/api/settings/me/private", user.Token))
            Assert.Equal(HttpStatusCode.NoContent, legacy.StatusCode);
        using (var stale = await PatchAsync(client, user.Token, next, new { theme = "light" }))
            await AssertProblemAsync(stale, 412);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SocialWorldDbContext>();
        var row = await db.UserSettings.AsNoTracking().SingleAsync(item => item.UserId == user.UserId);
        Assert.False(row.IsPrivate);
        Assert.Equal("dark", row.Theme);
    }

    [Fact]
    public async Task Patch_going_public_approves_pending_requests_except_across_a_block()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        var owner = await RegisterAndSignInAsync(factory, client, "go");
        var alice = await RegisterAndSignInAsync(factory, client, "gq");
        var carol = await RegisterAndSignInAsync(factory, client, "gr");

        var version = await SettingsVersionAsync(client, owner.Token);
        using (var makePrivate = await PatchAsync(client, owner.Token, version, new { isPrivate = true }))
        {
            Assert.Equal(HttpStatusCode.OK, makePrivate.StatusCode);
            version = (await makePrivate.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("version").GetString()!;
        }

        using (var request = await SendAsync(client, HttpMethod.Put, $"/api/follows/{owner.UserId}", alice.Token))
            Assert.Equal("requested", (await request.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("status").GetString());
        using (var block = await SendAsync(client, HttpMethod.Put, $"/api/blocks/{carol.UserId}", owner.Token))
            Assert.Equal(HttpStatusCode.NoContent, block.StatusCode);
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            // A request that slipped in beside the block must not become a follow.
            var db = scope.ServiceProvider.GetRequiredService<SocialWorldDbContext>();
            db.FollowRequests.Add(new FollowRequest
            {
                Id = Guid.NewGuid(), RequesterId = carol.UserId, TargetId = owner.UserId, CreatedAtUtc = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        }

        using (var makePublic = await PatchAsync(client, owner.Token, version, new { isPrivate = false }))
            Assert.Equal(HttpStatusCode.OK, makePublic.StatusCode);

        Assert.Equal((1, 0, 0, 0), await CountsAsync(factory, alice.UserId, owner.UserId));
        Assert.Equal((0, 0, 0, 0), await CountsAsync(factory, carol.UserId, owner.UserId));
    }

    [Fact]
    public async Task Concurrent_blocks_follows_and_settings_writes_stay_consistent()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        var alice = await RegisterAndSignInAsync(factory, client, "ra");
        var bob = await RegisterAndSignInAsync(factory, client, "rb");

        for (var round = 0; round < 4; round++)
        {
            var calls = Enumerable.Range(0, 5).Select(async index =>
            {
                var (method, path, token) = index == 2
                    ? (HttpMethod.Put, $"/api/blocks/{alice.UserId}", bob.Token)
                    : (HttpMethod.Put, $"/api/follows/{(index % 2 == 0 ? bob.UserId : alice.UserId)}",
                        index % 2 == 0 ? alice.Token : bob.Token);
                using var response = await SendAsync(client, method, path, token);
                return (index, response.StatusCode);
            });
            foreach (var (index, status) in await Task.WhenAll(calls))
            {
                if (index == 2)
                    Assert.Equal(HttpStatusCode.NoContent, status);
                else
                    Assert.Contains(status, new[] { HttpStatusCode.OK, HttpStatusCode.NotFound, HttpStatusCode.Conflict });
            }

            Assert.Equal((0, 0, 0, 0), await CountsAsync(factory, alice.UserId, bob.UserId));
            using var unblock = await SendAsync(client, HttpMethod.Delete, $"/api/blocks/{alice.UserId}", bob.Token);
            Assert.Equal(HttpStatusCode.NoContent, unblock.StatusCode);
        }

        var version = await SettingsVersionAsync(client, alice.Token);
        var patches = await Task.WhenAll(Enumerable.Range(0, 4).Select(async index =>
        {
            using var response = await PatchAsync(client, alice.Token, version, new { theme = index % 2 == 0 ? "dark" : "light" });
            return response.StatusCode;
        }));
        Assert.Equal(1, patches.Count(status => status == HttpStatusCode.OK));
        Assert.Equal(3, patches.Count(status => status == HttpStatusCode.PreconditionFailed));
    }

    private ApiTestFactory Factory() => new(fixture.Database(true).ConnectionString);

    private static async Task<(Guid UserId, string Username, string Token)> RegisterAndSignInAsync(
        ApiTestFactory factory, HttpClient client, string prefix)
    {
        var username = prefix + "_" + Guid.NewGuid().ToString("N")[..12];
        var email = username + "@example.test";
        const string password = "S0cialWorld!123";
        using var registration = await client.PostAsJsonAsync("/api/auth/register", new
        {
            displayName = "Privacy User",
            username,
            email,
            password,
            confirmPassword = password
        });
        Assert.Equal(HttpStatusCode.Created, registration.StatusCode);
        var userId = (await registration.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await users.FindByIdAsync(userId.ToString());
            user!.EmailConfirmed = true;
            Assert.True((await users.UpdateAsync(user)).Succeeded);
        }

        using var login = await client.PostAsJsonAsync("/api/auth/login", new { email, password });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var token = (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString();
        return (userId, username, token!);
    }

    private static async Task SetSuspendedAsync(ApiTestFactory factory, Guid userId, bool suspended)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await users.FindByIdAsync(userId.ToString());
        user!.IsSuspended = suspended;
        Assert.True((await users.UpdateAsync(user)).Succeeded);
    }

    /// <summary>Follows first→second, second→first, then requests first→second, second→first.</summary>
    private static async Task<(int, int, int, int)> CountsAsync(ApiTestFactory factory, Guid first, Guid second)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SocialWorldDbContext>();
        return (
            await db.UserFollows.CountAsync(follow => follow.FollowerId == first && follow.FollowedId == second),
            await db.UserFollows.CountAsync(follow => follow.FollowerId == second && follow.FollowedId == first),
            await db.FollowRequests.CountAsync(request => request.RequesterId == first && request.TargetId == second),
            await db.FollowRequests.CountAsync(request => request.RequesterId == second && request.TargetId == first));
    }

    private static async Task<int> CountBlocksAsync(ApiTestFactory factory, Guid blockerId, Guid blockedId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SocialWorldDbContext>();
        return await db.UserBlocks.CountAsync(block => block.BlockerId == blockerId && block.BlockedId == blockedId);
    }

    private static async Task<string> SettingsVersionAsync(HttpClient client, string token)
    {
        using var response = await SendAsync(client, HttpMethod.Get, "/api/settings/me", token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("version").GetString()!;
    }

    private static Task<HttpResponseMessage> PatchAsync(HttpClient client, string token, string? version, object body)
    {
        var request = Authorized(HttpMethod.Patch, "/api/settings/me", token);
        if (version is not null)
            request.Headers.TryAddWithoutValidation("If-Match", $"\"{version}\"");
        request.Content = JsonContent.Create(body);
        return client.SendAsync(request);
    }

    private static async Task<Guid[]> ListIdsAsync(HttpClient client, string path, string? token)
    {
        var page = await PageAsync(client, path, token);
        return page.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("userId").GetGuid()).ToArray();
    }

    private static async Task<HttpStatusCode> MediaStatusAsync(HttpClient client, string url, string token)
    {
        using var request = Authorized(HttpMethod.Get, url, token);
        using var response = await client.SendAsync(request);
        return response.StatusCode;
    }

    private static async Task<JsonElement> ProfileAsync(HttpClient client, string username, string? token)
    {
        using var response = await SendAsync(client, HttpMethod.Get, "/api/profiles/" + username, token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).Clone();
    }

    private static async Task<JsonElement> PageAsync(HttpClient client, string path, string? token)
    {
        using var response = await SendAsync(client, HttpMethod.Get, path, token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).Clone();
    }

    private static HttpRequestMessage Authorized(HttpMethod method, string path, string token)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return request;
    }

    private static Task<HttpResponseMessage> SendAsync(HttpClient client, HttpMethod method, string path, string? token)
    {
        var request = new HttpRequestMessage(method, path);
        if (token is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client.SendAsync(request);
    }

    private static MultipartFormDataContent ImageContent(byte[] bytes)
    {
        var content = new MultipartFormDataContent();
        var image = new ByteArrayContent(bytes);
        image.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        content.Add(image, "file", "avatar.png");
        return content;
    }

    private static async Task AssertProblemAsync(HttpResponseMessage response, int status)
    {
        Assert.Equal(status, (int)response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(status, body.GetProperty("status").GetInt32());
    }
}
