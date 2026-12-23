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
public sealed class FollowApiTests(SqlServerFixture fixture)
{
    [Fact]
    public async Task Public_follow_is_idempotent_and_updates_counts_lists_and_relationship()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        var alice = await RegisterAndSignInAsync(factory, client, "fa");
        var bob = await RegisterAndSignInAsync(factory, client, "fb");

        for (var attempt = 0; attempt < 2; attempt++)
        {
            using var follow = await SendAsync(client, HttpMethod.Put, $"/api/follows/{bob.UserId}", alice.Token);
            Assert.Equal(HttpStatusCode.OK, follow.StatusCode);
            var status = await follow.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(bob.UserId, status.GetProperty("userId").GetGuid());
            Assert.Equal("following", status.GetProperty("status").GetString());
        }

        Assert.Equal(1, await CountFollowsAsync(factory, alice.UserId, bob.UserId));
        var bobPublic = await ProfileAsync(client, bob.Username, null);
        Assert.Equal(1, bobPublic.GetProperty("followerCount").GetInt32());
        Assert.Equal(0, bobPublic.GetProperty("followingCount").GetInt32());
        Assert.False(bobPublic.GetProperty("isPrivate").GetBoolean());
        Assert.Equal(JsonValueKind.Null, bobPublic.GetProperty("relationship").ValueKind);
        Assert.Equal("following", (await ProfileAsync(client, bob.Username, alice.Token)).GetProperty("relationship").GetString());
        Assert.Equal("none", (await ProfileAsync(client, alice.Username, bob.Token)).GetProperty("relationship").GetString());
        Assert.Equal("self", (await ProfileAsync(client, bob.Username, bob.Token)).GetProperty("relationship").GetString());
        Assert.Equal(1, (await ProfileAsync(client, alice.Username, null)).GetProperty("followingCount").GetInt32());

        var followers = await PageAsync(client, $"/api/users/{bob.UserId}/followers", null);
        var item = Assert.Single(followers.GetProperty("items").EnumerateArray());
        Assert.Equal(alice.UserId, item.GetProperty("userId").GetGuid());
        Assert.Equal(alice.Username, item.GetProperty("username").GetString());
        Assert.False(item.TryGetProperty("email", out _));
        Assert.False(followers.GetProperty("hasMore").GetBoolean());
        Assert.Equal(JsonValueKind.Null, followers.GetProperty("nextCursor").ValueKind);
        var following = await PageAsync(client, $"/api/users/{alice.UserId}/following", null);
        Assert.Equal(bob.UserId, Assert.Single(following.GetProperty("items").EnumerateArray()).GetProperty("userId").GetGuid());

        using (var self = await SendAsync(client, HttpMethod.Put, $"/api/follows/{alice.UserId}", alice.Token))
            await AssertProblemAsync(self, 400);
        using (var unknown = await SendAsync(client, HttpMethod.Put, $"/api/follows/{Guid.NewGuid()}", alice.Token))
            await AssertProblemAsync(unknown, 404);
        using (var anonymous = await client.PutAsync($"/api/follows/{bob.UserId}", null))
            Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        using (var missingList = await client.GetAsync($"/api/users/{Guid.NewGuid()}/followers"))
            await AssertProblemAsync(missingList, 404);

        for (var attempt = 0; attempt < 2; attempt++)
        {
            using var unfollow = await SendAsync(client, HttpMethod.Delete, $"/api/follows/{bob.UserId}", alice.Token);
            Assert.Equal(HttpStatusCode.NoContent, unfollow.StatusCode);
        }

        Assert.Equal(0, await CountFollowsAsync(factory, alice.UserId, bob.UserId));
        Assert.Equal(0, (await ProfileAsync(client, bob.Username, null)).GetProperty("followerCount").GetInt32());
        using (var selfUnfollow = await SendAsync(client, HttpMethod.Delete, $"/api/follows/{alice.UserId}", alice.Token))
            await AssertProblemAsync(selfUnfollow, 400);
        using (var unknownUnfollow = await SendAsync(client, HttpMethod.Delete, $"/api/follows/{Guid.NewGuid()}", alice.Token))
            await AssertProblemAsync(unknownUnfollow, 404);
    }

    [Fact]
    public async Task Private_account_requests_need_the_recipient_to_approve_or_decline()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        var alice = await RegisterAndSignInAsync(factory, client, "pa");
        var bob = await RegisterAndSignInAsync(factory, client, "pb");
        var carol = await RegisterAndSignInAsync(factory, client, "pc");

        using (var makePrivate = await SendAsync(client, HttpMethod.Put, "/api/settings/me/private", bob.Token))
            Assert.Equal(HttpStatusCode.NoContent, makePrivate.StatusCode);
        using (var again = await SendAsync(client, HttpMethod.Put, "/api/settings/me/private", bob.Token))
            Assert.Equal(HttpStatusCode.NoContent, again.StatusCode);
        Assert.True((await ProfileAsync(client, bob.Username, null)).GetProperty("isPrivate").GetBoolean());
        using (var hidden = await client.GetAsync($"/api/users/{bob.UserId}/followers"))
            await AssertProblemAsync(hidden, 404);
        using (var hiddenFollowing = await SendAsync(client, HttpMethod.Get, $"/api/users/{bob.UserId}/following", alice.Token))
            await AssertProblemAsync(hiddenFollowing, 404);
        Assert.Equal(HttpStatusCode.OK,
            (await SendAsync(client, HttpMethod.Get, $"/api/users/{bob.UserId}/followers", bob.Token)).StatusCode);

        for (var attempt = 0; attempt < 2; attempt++)
        {
            using var request = await SendAsync(client, HttpMethod.Put, $"/api/follows/{bob.UserId}", alice.Token);
            Assert.Equal(HttpStatusCode.OK, request.StatusCode);
            Assert.Equal("requested", (await request.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("status").GetString());
        }

        Assert.Equal(0, await CountFollowsAsync(factory, alice.UserId, bob.UserId));
        Assert.Equal("requested", (await ProfileAsync(client, bob.Username, alice.Token)).GetProperty("relationship").GetString());
        var restricted = await ProfileAsync(client, bob.Username, null);
        Assert.True(restricted.GetProperty("isRestricted").GetBoolean());
        Assert.Equal(JsonValueKind.Null, restricted.GetProperty("followerCount").ValueKind);

        var carolInbox = await PageAsync(client, "/api/follow-requests", carol.Token);
        Assert.Empty(carolInbox.GetProperty("items").EnumerateArray());
        var bobInbox = await PageAsync(client, "/api/follow-requests", bob.Token);
        var pending = Assert.Single(bobInbox.GetProperty("items").EnumerateArray());
        Assert.Equal(alice.UserId, pending.GetProperty("userId").GetGuid());
        Assert.Equal(alice.Username, pending.GetProperty("username").GetString());
        var requestId = pending.GetProperty("id").GetGuid();

        using (var stranger = await SendAsync(client, HttpMethod.Post, $"/api/follow-requests/{requestId}/approve", carol.Token))
            await AssertProblemAsync(stranger, 404);
        using (var strangerDecline = await SendAsync(client, HttpMethod.Delete, $"/api/follow-requests/{requestId}", carol.Token))
            await AssertProblemAsync(strangerDecline, 404);
        using (var requesterApprove = await SendAsync(client, HttpMethod.Post, $"/api/follow-requests/{requestId}/approve", alice.Token))
            await AssertProblemAsync(requesterApprove, 404);
        using (var anonymous = await client.PostAsync($"/api/follow-requests/{requestId}/approve", null))
            Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        using (var approve = await SendAsync(client, HttpMethod.Post, $"/api/follow-requests/{requestId}/approve", bob.Token))
            Assert.Equal(HttpStatusCode.NoContent, approve.StatusCode);
        using (var replay = await SendAsync(client, HttpMethod.Post, $"/api/follow-requests/{requestId}/approve", bob.Token))
            await AssertProblemAsync(replay, 404);

        Assert.Equal(1, await CountFollowsAsync(factory, alice.UserId, bob.UserId));
        Assert.Equal("following", (await ProfileAsync(client, bob.Username, alice.Token)).GetProperty("relationship").GetString());
        var visible = await PageAsync(client, $"/api/users/{bob.UserId}/followers", alice.Token);
        Assert.Equal(alice.UserId, Assert.Single(visible.GetProperty("items").EnumerateArray()).GetProperty("userId").GetGuid());
        using (var stillHidden = await SendAsync(client, HttpMethod.Get, $"/api/users/{bob.UserId}/followers", carol.Token))
            await AssertProblemAsync(stillHidden, 404);

        using (var carolRequest = await SendAsync(client, HttpMethod.Put, $"/api/follows/{bob.UserId}", carol.Token))
            Assert.Equal(HttpStatusCode.OK, carolRequest.StatusCode);
        var carolRequestId = Assert.Single((await PageAsync(client, "/api/follow-requests", bob.Token))
            .GetProperty("items").EnumerateArray()).GetProperty("id").GetGuid();
        using (var decline = await SendAsync(client, HttpMethod.Delete, $"/api/follow-requests/{carolRequestId}", bob.Token))
            Assert.Equal(HttpStatusCode.NoContent, decline.StatusCode);
        using (var declineAgain = await SendAsync(client, HttpMethod.Delete, $"/api/follow-requests/{carolRequestId}", bob.Token))
            await AssertProblemAsync(declineAgain, 404);
        Assert.Equal(0, await CountFollowsAsync(factory, carol.UserId, bob.UserId));
        Assert.Equal("none", (await ProfileAsync(client, bob.Username, carol.Token)).GetProperty("relationship").GetString());

        using (var resend = await SendAsync(client, HttpMethod.Put, $"/api/follows/{bob.UserId}", carol.Token))
            Assert.Equal(HttpStatusCode.OK, resend.StatusCode);
        using (var cancel = await SendAsync(client, HttpMethod.Delete, $"/api/follows/{bob.UserId}", carol.Token))
            Assert.Equal(HttpStatusCode.NoContent, cancel.StatusCode);
        Assert.Empty((await PageAsync(client, "/api/follow-requests", bob.Token)).GetProperty("items").EnumerateArray());
    }

    [Fact]
    public async Task Going_public_approves_pending_requests_from_active_accounts()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        var alice = await RegisterAndSignInAsync(factory, client, "ga");
        var bob = await RegisterAndSignInAsync(factory, client, "gb");
        var carol = await RegisterAndSignInAsync(factory, client, "gc");
        var dave = await RegisterAndSignInAsync(factory, client, "gd");

        using (var makePrivate = await SendAsync(client, HttpMethod.Put, "/api/settings/me/private", bob.Token))
            Assert.Equal(HttpStatusCode.NoContent, makePrivate.StatusCode);
        foreach (var requester in new[] { alice, carol, dave })
        {
            using var request = await SendAsync(client, HttpMethod.Put, $"/api/follows/{bob.UserId}", requester.Token);
            Assert.Equal(HttpStatusCode.OK, request.StatusCode);
        }

        await SetSuspendedAsync(factory, dave.UserId, true);
        Assert.Equal(2, (await PageAsync(client, "/api/follow-requests", bob.Token)).GetProperty("items").GetArrayLength());

        using (var makePublic = await SendAsync(client, HttpMethod.Delete, "/api/settings/me/private", bob.Token))
            Assert.Equal(HttpStatusCode.NoContent, makePublic.StatusCode);

        Assert.Equal(1, await CountFollowsAsync(factory, alice.UserId, bob.UserId));
        Assert.Equal(1, await CountFollowsAsync(factory, carol.UserId, bob.UserId));
        Assert.Equal(0, await CountFollowsAsync(factory, dave.UserId, bob.UserId));
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SocialWorldDbContext>();
            Assert.Equal(0, await db.FollowRequests.CountAsync(request => request.TargetId == bob.UserId));
            Assert.False(await db.UserSettings.Where(settings => settings.UserId == bob.UserId).Select(settings => settings.IsPrivate).SingleAsync());
        }

        var profile = await ProfileAsync(client, bob.Username, null);
        Assert.False(profile.GetProperty("isPrivate").GetBoolean());
        Assert.Equal(2, profile.GetProperty("followerCount").GetInt32());
        using (var anonymous = await client.PutAsync("/api/settings/me/private", null))
            Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
    }

    [Fact]
    public async Task Lists_page_newest_first_with_stable_cursors_and_hide_suspended_accounts()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        var target = await RegisterAndSignInAsync(factory, client, "lt");
        var followers = new List<Guid>();
        var tied = new DateTime(2026, 11, 1, 12, 0, 0, DateTimeKind.Utc);
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            for (var index = 0; index < 4; index++)
            {
                var name = "lf" + Guid.NewGuid().ToString("N")[..12];
                var user = new ApplicationUser
                {
                    Id = Guid.NewGuid(),
                    UserName = name,
                    Email = name + "@example.test",
                    DisplayName = "List Follower",
                    CreatedAtUtc = DateTime.UtcNow
                };
                Assert.True((await users.CreateAsync(user)).Succeeded);
                followers.Add(user.Id);
            }

            var db = scope.ServiceProvider.GetRequiredService<SocialWorldDbContext>();
            db.UserFollows.AddRange(
                new UserFollow { FollowerId = followers[0], FollowedId = target.UserId, CreatedAtUtc = tied.AddMinutes(-10) },
                new UserFollow { FollowerId = followers[1], FollowedId = target.UserId, CreatedAtUtc = tied },
                new UserFollow { FollowerId = followers[2], FollowedId = target.UserId, CreatedAtUtc = tied },
                new UserFollow { FollowerId = followers[3], FollowedId = target.UserId, CreatedAtUtc = tied.AddMinutes(5) });
            await db.SaveChangesAsync();
        }

        var expected = new[] { followers[3] }
            .Concat(new[] { followers[1], followers[2] }.OrderByDescending(id => new System.Data.SqlTypes.SqlGuid(id)))
            .Append(followers[0])
            .ToArray();

        var seen = new List<Guid>();
        string? cursor = null;
        var pages = 0;
        do
        {
            var path = $"/api/users/{target.UserId}/followers?limit=2" + (cursor is null ? "" : "&cursor=" + Uri.EscapeDataString(cursor));
            var page = await PageAsync(client, path, null);
            seen.AddRange(page.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("userId").GetGuid()));
            cursor = page.GetProperty("hasMore").GetBoolean() ? page.GetProperty("nextCursor").GetString() : null;
            pages++;
        }
        while (cursor is not null && pages < 5);

        Assert.Equal(2, pages);
        Assert.Equal(expected, seen);

        foreach (var invalid in new[] { "?limit=0", "?limit=51", "?cursor=%21%21", "?cursor=AAAA", "?limit=abc" })
        {
            using var response = await client.GetAsync($"/api/users/{target.UserId}/followers" + invalid);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        await SetSuspendedAsync(factory, followers[3], true);
        var afterSuspension = await PageAsync(client, $"/api/users/{target.UserId}/followers?limit=50", null);
        Assert.Equal(expected.Skip(1), afterSuspension.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("userId").GetGuid()));
        Assert.Equal(3, (await ProfileAsync(client, target.Username, null)).GetProperty("followerCount").GetInt32());

        await SetSuspendedAsync(factory, target.UserId, true);
        using (var suspendedTarget = await client.GetAsync($"/api/users/{target.UserId}/followers"))
            await AssertProblemAsync(suspendedTarget, 404);
    }

    [Fact]
    public async Task Concurrent_follows_and_approvals_leave_exactly_one_row()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        var alice = await RegisterAndSignInAsync(factory, client, "ca");
        var bob = await RegisterAndSignInAsync(factory, client, "cb");
        var carol = await RegisterAndSignInAsync(factory, client, "cc");

        var follows = await Task.WhenAll(Enumerable.Range(0, 6).Select(async _ =>
        {
            using var response = await SendAsync(client, HttpMethod.Put, $"/api/follows/{bob.UserId}", alice.Token);
            return response.StatusCode;
        }));
        Assert.All(follows, status => Assert.Equal(HttpStatusCode.OK, status));
        Assert.Equal(1, await CountFollowsAsync(factory, alice.UserId, bob.UserId));

        using (var makePrivate = await SendAsync(client, HttpMethod.Put, "/api/settings/me/private", bob.Token))
            Assert.Equal(HttpStatusCode.NoContent, makePrivate.StatusCode);
        var requests = await Task.WhenAll(Enumerable.Range(0, 6).Select(async _ =>
        {
            using var response = await SendAsync(client, HttpMethod.Put, $"/api/follows/{bob.UserId}", carol.Token);
            return response.StatusCode;
        }));
        Assert.All(requests, status => Assert.Equal(HttpStatusCode.OK, status));
        var requestId = Assert.Single((await PageAsync(client, "/api/follow-requests", bob.Token))
            .GetProperty("items").EnumerateArray()).GetProperty("id").GetGuid();

        var approvals = await Task.WhenAll(Enumerable.Range(0, 4).Select(async _ =>
        {
            using var response = await SendAsync(client, HttpMethod.Post, $"/api/follow-requests/{requestId}/approve", bob.Token);
            return response.StatusCode;
        }));
        Assert.Equal(1, approvals.Count(status => status == HttpStatusCode.NoContent));
        Assert.Equal(3, approvals.Count(status => status == HttpStatusCode.NotFound));
        Assert.Equal(1, await CountFollowsAsync(factory, carol.UserId, bob.UserId));

        var toggles = await Task.WhenAll(Enumerable.Range(0, 4).Select(async index =>
        {
            using var response = await SendAsync(
                client, index % 2 == 0 ? HttpMethod.Put : HttpMethod.Delete, "/api/settings/me/private", alice.Token);
            return response.StatusCode;
        }));
        Assert.All(toggles, status => Assert.Equal(HttpStatusCode.NoContent, status));
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SocialWorldDbContext>();
        Assert.Equal(1, await db.UserSettings.CountAsync(settings => settings.UserId == alice.UserId));
    }

    [Fact]
    public async Task Suspended_accounts_cannot_be_followed_or_counted()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        var alice = await RegisterAndSignInAsync(factory, client, "sa");
        var bob = await RegisterAndSignInAsync(factory, client, "sb");
        var carol = await RegisterAndSignInAsync(factory, client, "sc");

        using (var follow = await SendAsync(client, HttpMethod.Put, $"/api/follows/{carol.UserId}", alice.Token))
            Assert.Equal(HttpStatusCode.OK, follow.StatusCode);
        using (var follow = await SendAsync(client, HttpMethod.Put, $"/api/follows/{carol.UserId}", bob.Token))
            Assert.Equal(HttpStatusCode.OK, follow.StatusCode);
        Assert.Equal(2, (await ProfileAsync(client, carol.Username, null)).GetProperty("followerCount").GetInt32());

        await SetSuspendedAsync(factory, bob.UserId, true);
        Assert.Equal(1, (await ProfileAsync(client, carol.Username, null)).GetProperty("followerCount").GetInt32());
        using (var followSuspended = await SendAsync(client, HttpMethod.Put, $"/api/follows/{bob.UserId}", alice.Token))
            await AssertProblemAsync(followSuspended, 404);
        using (var unfollowSuspended = await SendAsync(client, HttpMethod.Delete, $"/api/follows/{bob.UserId}", alice.Token))
            Assert.Equal(HttpStatusCode.NoContent, unfollowSuspended.StatusCode);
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
            displayName = "Follow User",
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

    private static async Task<int> CountFollowsAsync(ApiTestFactory factory, Guid followerId, Guid followedId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SocialWorldDbContext>();
        return await db.UserFollows.CountAsync(follow => follow.FollowerId == followerId && follow.FollowedId == followedId);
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

    private static Task<HttpResponseMessage> SendAsync(HttpClient client, HttpMethod method, string path, string? token)
    {
        var request = new HttpRequestMessage(method, path);
        if (token is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client.SendAsync(request);
    }

    private static async Task AssertProblemAsync(HttpResponseMessage response, int status)
    {
        Assert.Equal(status, (int)response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(status, body.GetProperty("status").GetInt32());
    }
}
