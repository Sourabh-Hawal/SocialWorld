using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SocialWorld.Infrastructure.Identity;
using Xunit;

namespace SocialWorld.IntegrationTests;

[Collection(SqlServerCollection.Name)]
public sealed class PostsApiTests(SqlServerFixture fixture)
{
    private static readonly byte[] OnePixelPng = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==");

    [Fact]
    public async Task Owner_can_create_read_edit_archive_restore_and_delete_a_post()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        var owner = await RegisterAndSignInAsync(factory, client, "po");
        var tagged = await RegisterAndSignInAsync(factory, client, "pt");

        using var createdResponse = await CreatePostAsync(
            client, owner.Token, OnePixelPng, "Morning light", "Pune", ["#Dawn", "Social"], [tagged.UserId], "soft dawn");
        Assert.Equal(HttpStatusCode.Created, createdResponse.StatusCode);
        var created = await createdResponse.Content.ReadFromJsonAsync<JsonElement>();
        var postId = created.GetProperty("id").GetGuid();
        Assert.Equal("Morning light", created.GetProperty("caption").GetString());
        Assert.Equal("Pune", created.GetProperty("location").GetString());
        Assert.Equal(
            ["Dawn", "Social"],
            created.GetProperty("hashtags").EnumerateArray().Select(item => item.GetString()!).ToArray());
        Assert.Equal(tagged.UserId, Assert.Single(created.GetProperty("userTags").EnumerateArray()).GetProperty("userId").GetGuid());
        var media = Assert.Single(created.GetProperty("media").EnumerateArray());
        var assetId = media.GetProperty("assetId").GetGuid();
        Assert.Equal("/api/media/" + assetId.ToString("D"), media.GetProperty("url").GetString());
        Assert.Equal("soft dawn", media.GetProperty("altText").GetString());
        Assert.False(created.GetProperty("isArchived").GetBoolean());
        var version = created.GetProperty("version").GetString();
        Assert.False(string.IsNullOrWhiteSpace(version));
        Assert.Equal($"\"{version}\"", createdResponse.Headers.ETag!.Tag);

        using (var mediaResponse = await SendAsync(client, HttpMethod.Get, $"/api/media/{assetId:D}", owner.Token))
        {
            Assert.Equal(HttpStatusCode.OK, mediaResponse.StatusCode);
            Assert.Equal("image/png", mediaResponse.Content.Headers.ContentType!.MediaType);
        }

        using (var anonymousMedia = await client.GetAsync($"/api/media/{assetId:D}"))
            await AssertProblemAsync(anonymousMedia, 401);

        var listed = await PageAsync(client, $"/api/users/{owner.UserId}/posts", owner.Token);
        Assert.Equal(postId, Assert.Single(listed.GetProperty("items").EnumerateArray()).GetProperty("id").GetGuid());
        Assert.Equal(1, (await ProfileAsync(client, owner.Username, owner.Token)).GetProperty("postCount").GetInt32());

        using var missingVersion = Authorized(HttpMethod.Patch, $"/api/posts/{postId:D}", owner.Token);
        missingVersion.Content = JsonContent.Create(new { caption = "Updated", location = (string?)null, hashtags = Array.Empty<string>(), taggedUserIds = Array.Empty<Guid>() });
        using (var missingResponse = await client.SendAsync(missingVersion))
            await AssertProblemAsync(missingResponse, 428);

        using var update = Authorized(HttpMethod.Patch, $"/api/posts/{postId:D}", owner.Token);
        update.Headers.TryAddWithoutValidation("If-Match", $"\"{version}\"");
        update.Content = JsonContent.Create(new
        {
            caption = "Updated caption",
            location = "Mumbai",
            hashtags = new[] { "Updated" },
            taggedUserIds = Array.Empty<Guid>()
        });
        using var updatedResponse = await client.SendAsync(update);
        Assert.Equal(HttpStatusCode.OK, updatedResponse.StatusCode);
        var updated = await updatedResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Updated caption", updated.GetProperty("caption").GetString());
        Assert.Equal("Mumbai", updated.GetProperty("location").GetString());
        Assert.Equal("Updated", Assert.Single(updated.GetProperty("hashtags").EnumerateArray()).GetString());
        Assert.Empty(updated.GetProperty("userTags").EnumerateArray());
        var nextVersion = updated.GetProperty("version").GetString();
        Assert.NotEqual(version, nextVersion);

        using (var stale = Authorized(HttpMethod.Patch, $"/api/posts/{postId:D}", owner.Token))
        {
            stale.Headers.TryAddWithoutValidation("If-Match", $"\"{version}\"");
            stale.Content = JsonContent.Create(new { caption = "Stale", location = (string?)null, hashtags = Array.Empty<string>(), taggedUserIds = Array.Empty<Guid>() });
            using var staleResponse = await client.SendAsync(stale);
            await AssertProblemAsync(staleResponse, 412);
        }

        using (var archive = await SendAsync(client, HttpMethod.Put, $"/api/posts/{postId:D}/archive", owner.Token))
            Assert.Equal(HttpStatusCode.NoContent, archive.StatusCode);
        using (var again = await SendAsync(client, HttpMethod.Put, $"/api/posts/{postId:D}/archive", owner.Token))
            await AssertProblemAsync(again, 409);
        Assert.Equal(0, (await ProfileAsync(client, owner.Username, null)).GetProperty("postCount").GetInt32());
        Assert.Empty((await PageAsync(client, $"/api/users/{owner.UserId}/posts", tagged.Token)).GetProperty("items").EnumerateArray());
        var ownerList = await PageAsync(client, $"/api/users/{owner.UserId}/posts", owner.Token);
        Assert.True(Assert.Single(ownerList.GetProperty("items").EnumerateArray()).GetProperty("isArchived").GetBoolean());
        using (var restore = await SendAsync(client, HttpMethod.Delete, $"/api/posts/{postId:D}/archive", owner.Token))
            Assert.Equal(HttpStatusCode.NoContent, restore.StatusCode);
        Assert.Equal(1, (await ProfileAsync(client, owner.Username, null)).GetProperty("postCount").GetInt32());

        using (var delete = await SendAsync(client, HttpMethod.Delete, $"/api/posts/{postId:D}", owner.Token))
            Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        using (var missing = await SendAsync(client, HttpMethod.Get, $"/api/posts/{postId:D}", owner.Token))
            await AssertProblemAsync(missing, 404);
        using (var mediaGone = await SendAsync(client, HttpMethod.Get, $"/api/media/{assetId:D}", owner.Token))
            await AssertProblemAsync(mediaGone, 404);
        Assert.Equal(0, (await ProfileAsync(client, owner.Username, owner.Token)).GetProperty("postCount").GetInt32());
    }

    [Fact]
    public async Task Privacy_and_blocks_hide_posts_and_media()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        var owner = await RegisterAndSignInAsync(factory, client, "pp");
        var follower = await RegisterAndSignInAsync(factory, client, "pf");
        var stranger = await RegisterAndSignInAsync(factory, client, "ps");

        using var createdResponse = await CreatePostAsync(client, owner.Token, OnePixelPng, "Private note", null, null, null, null);
        var created = await createdResponse.Content.ReadFromJsonAsync<JsonElement>();
        var postId = created.GetProperty("id").GetGuid();
        var assetUrl = created.GetProperty("media")[0].GetProperty("url").GetString()!;

        using (var makePrivate = await SendAsync(client, HttpMethod.Put, "/api/settings/me/private", owner.Token))
            Assert.Equal(HttpStatusCode.NoContent, makePrivate.StatusCode);
        using (var follow = await SendAsync(client, HttpMethod.Put, $"/api/follows/{owner.UserId}", follower.Token))
            Assert.Equal("requested", (await follow.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("status").GetString());

        using (var hidden = await SendAsync(client, HttpMethod.Get, $"/api/posts/{postId:D}", stranger.Token))
            await AssertProblemAsync(hidden, 404);
        using (var hiddenMedia = await SendAsync(client, HttpMethod.Get, assetUrl, stranger.Token))
            await AssertProblemAsync(hiddenMedia, 404);
        using (var hiddenList = await SendAsync(client, HttpMethod.Get, $"/api/users/{owner.UserId}/posts", stranger.Token))
            await AssertProblemAsync(hiddenList, 404);
        Assert.Equal(JsonValueKind.Null, (await ProfileAsync(client, owner.Username, stranger.Token)).GetProperty("postCount").ValueKind);

        var requests = await PageAsync(client, "/api/follow-requests", owner.Token);
        var requestId = Assert.Single(requests.GetProperty("items").EnumerateArray()).GetProperty("id").GetGuid();
        using (var approve = await SendAsync(client, HttpMethod.Post, $"/api/follow-requests/{requestId:D}/approve", owner.Token))
            Assert.Equal(HttpStatusCode.NoContent, approve.StatusCode);

        using (var visible = await SendAsync(client, HttpMethod.Get, $"/api/posts/{postId:D}", follower.Token))
            Assert.Equal(HttpStatusCode.OK, visible.StatusCode);
        using (var visibleMedia = await SendAsync(client, HttpMethod.Get, assetUrl, follower.Token))
            Assert.Equal(HttpStatusCode.OK, visibleMedia.StatusCode);

        using (var block = await SendAsync(client, HttpMethod.Put, $"/api/blocks/{owner.UserId}", stranger.Token))
            Assert.Equal(HttpStatusCode.NoContent, block.StatusCode);
        using (var blockedPost = await SendAsync(client, HttpMethod.Get, $"/api/posts/{postId:D}", stranger.Token))
            await AssertProblemAsync(blockedPost, 404);
        using (var blockedMedia = await SendAsync(client, HttpMethod.Get, assetUrl, stranger.Token))
            await AssertProblemAsync(blockedMedia, 404);

        using (var otherEdit = Authorized(HttpMethod.Patch, $"/api/posts/{postId:D}", follower.Token))
        {
            otherEdit.Headers.TryAddWithoutValidation("If-Match", $"\"{created.GetProperty("version").GetString()}\"");
            otherEdit.Content = JsonContent.Create(new { caption = "Hacked", location = (string?)null, hashtags = Array.Empty<string>(), taggedUserIds = Array.Empty<Guid>() });
            using var response = await client.SendAsync(otherEdit);
            await AssertProblemAsync(response, 404);
        }
    }

    [Fact]
    public async Task Create_rejects_invalid_images_and_field_bounds()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        var owner = await RegisterAndSignInAsync(factory, client, "pv");

        using (var empty = await CreatePostAsync(client, owner.Token, [], null, null, null, null, null))
            await AssertProblemAsync(empty, 400);
        using (var corrupt = await CreatePostAsync(client, owner.Token, [1, 2, 3, 4], null, null, null, null, null))
            await AssertProblemAsync(corrupt, 415);
        using (var oversizedCaption = await CreatePostAsync(
                   client, owner.Token, OnePixelPng, new string('c', 2201), null, null, null, null))
            await AssertProblemAsync(oversizedCaption, 400);
        using (var badHashtag = await CreatePostAsync(client, owner.Token, OnePixelPng, "ok", null, ["bad-tag!"], null, null))
            await AssertProblemAsync(badHashtag, 400);
        using (var anonymous = await CreatePostAsync(client, null, OnePixelPng, "ok", null, null, null, null))
            await AssertProblemAsync(anonymous, 401);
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
            displayName = "Posts User",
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

    private static async Task<HttpResponseMessage> CreatePostAsync(
        HttpClient client,
        string? token,
        byte[] image,
        string? caption,
        string? location,
        IReadOnlyList<string>? hashtags,
        IReadOnlyList<Guid>? taggedUserIds,
        string? altText)
    {
        using var content = new MultipartFormDataContent();
        var file = new ByteArrayContent(image);
        if (image.Length > 0)
            file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        content.Add(file, "images", "post.png");

        if (caption is not null)
            content.Add(new StringContent(caption), "caption");
        if (location is not null)
            content.Add(new StringContent(location), "location");
        if (hashtags is not null)
            content.Add(new StringContent(JsonSerializer.Serialize(hashtags)), "hashtags");
        if (taggedUserIds is not null)
            content.Add(new StringContent(JsonSerializer.Serialize(taggedUserIds)), "taggedUserIds");
        if (altText is not null)
            content.Add(new StringContent(altText), "altText");

        var request = new HttpRequestMessage(HttpMethod.Post, "/api/posts") { Content = content };
        if (token is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await client.SendAsync(request);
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

    private static async Task AssertProblemAsync(HttpResponseMessage response, int status)
    {
        Assert.Equal(status, (int)response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(status, body.GetProperty("status").GetInt32());
    }
}
