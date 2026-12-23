using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SocialWorld.Infrastructure.Identity;
using SocialWorld.Infrastructure.Persistence;
using SocialWorld.Infrastructure.Persistence.Follows;
using SocialWorld.Infrastructure.Persistence.Privacy;
using SocialWorld.Infrastructure.Persistence.Stories;
using Xunit;

namespace SocialWorld.IntegrationTests;

/// <summary>HTTP, SQL and live-policy coverage for the Phase 16 stories contract.</summary>
[Collection(SqlServerCollection.Name)]
public sealed class StoriesApiTests(SqlServerFixture fixture)
{
    private static readonly byte[] OnePixelPng = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==");

    [Fact]
    public async Task Story_upload_returns_protected_media_and_exactly_twenty_four_hour_expiry()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true);
        var owner = EngagementApiTests.User();
        db.Users.Add(owner);
        await db.SaveChangesAsync();

        using var response = await UploadAsync(client, owner.Id, OnePixelPng, "image/png", "file");
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var story = await response.Content.ReadFromJsonAsync<JsonElement>();
        var created = story.GetProperty("createdAtUtc").GetDateTime();
        var expires = story.GetProperty("expiresAtUtc").GetDateTime();
        Assert.Equal(TimeSpan.FromHours(24), expires - created);
        Assert.Equal(owner.Id, story.GetProperty("userId").GetGuid());
        var media = Assert.Single(story.GetProperty("media").EnumerateArray());
        Assert.Equal("image", media.GetProperty("kind").GetString());
        Assert.Equal("image/png", media.GetProperty("contentType").GetString());
        var assetId = media.GetProperty("assetId").GetGuid();
        Assert.Equal($"/api/media/{assetId:D}", media.GetProperty("url").GetString());

        var storyId = story.GetProperty("id").GetGuid();
        using (var read = await SendAsync(client, owner.Id, HttpMethod.Get, $"/api/stories/{storyId:D}"))
            Assert.Equal(HttpStatusCode.OK, read.StatusCode);
        using (var list = await SendAsync(client, owner.Id, HttpMethod.Get, "/api/stories"))
        {
            Assert.Equal(HttpStatusCode.OK, list.StatusCode);
            var page = await list.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Contains(page.GetProperty("items").EnumerateArray(), item => item.GetProperty("id").GetGuid() == storyId);
        }
        using (var mediaResponse = await SendAsync(client, owner.Id, HttpMethod.Get, $"/api/media/{assetId:D}"))
        {
            Assert.Equal(HttpStatusCode.OK, mediaResponse.StatusCode);
            Assert.Equal("image/png", mediaResponse.Content.Headers.ContentType!.MediaType);
        }
    }

    [Fact]
    public async Task Story_upload_rejects_missing_unsupported_and_corrupt_media()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true);
        var owner = EngagementApiTests.User();
        db.Users.Add(owner);
        await db.SaveChangesAsync();

        using (var missing = await UploadAsync(client, owner.Id, [], "image/png", "file"))
            Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
        using (var unsupported = await UploadAsync(client, owner.Id, [1, 2, 3, 4], "application/octet-stream", "file"))
            Assert.Equal(HttpStatusCode.UnsupportedMediaType, unsupported.StatusCode);
        using (var corrupt = await UploadAsync(client, owner.Id, [0, 0, 0, 0, 0, 0], "image/png", "file"))
            Assert.Equal(HttpStatusCode.BadRequest, corrupt.StatusCode);
        using (var anonymous = await UploadAsync(client, null, OnePixelPng, "image/png", "file"))
            Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
    }

    [Fact]
    public async Task Stories_apply_private_follow_and_block_policy_on_every_read()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true);
        var publicOwner = EngagementApiTests.User();
        var privateOwner = EngagementApiTests.User();
        var stranger = EngagementApiTests.User();
        var follower = EngagementApiTests.User();
        db.Users.AddRange(publicOwner, privateOwner, stranger, follower);
        db.UserSettings.Add(new UserSettings { UserId = privateOwner.Id, IsPrivate = true });
        db.UserFollows.Add(new UserFollow { FollowerId = follower.Id, FollowedId = privateOwner.Id, CreatedAtUtc = DateTime.UtcNow });
        var publicStory = Story(publicOwner.Id);
        var privateStory = Story(privateOwner.Id);
        db.Stories.AddRange(publicStory, privateStory);
        await db.SaveChangesAsync();

        var strangerPage = await GetJsonAsync(client, stranger.Id, "/api/stories");
        Assert.Contains(strangerPage.GetProperty("items").EnumerateArray(), item => item.GetProperty("id").GetGuid() == publicStory.Id);
        Assert.DoesNotContain(strangerPage.GetProperty("items").EnumerateArray(), item => item.GetProperty("id").GetGuid() == privateStory.Id);
        var followerPage = await GetJsonAsync(client, follower.Id, "/api/stories");
        Assert.Contains(followerPage.GetProperty("items").EnumerateArray(), item => item.GetProperty("id").GetGuid() == privateStory.Id);

        db.UserBlocks.Add(new UserBlock { BlockerId = stranger.Id, BlockedId = publicOwner.Id, CreatedAtUtc = DateTime.UtcNow });
        await db.SaveChangesAsync();
        using (var hidden = await SendAsync(client, stranger.Id, HttpMethod.Get, $"/api/stories/{publicStory.Id:D}"))
            Assert.Equal(HttpStatusCode.NotFound, hidden.StatusCode);
        var afterBlock = await GetJsonAsync(client, stranger.Id, "/api/stories");
        Assert.DoesNotContain(afterBlock.GetProperty("items").EnumerateArray(), item => item.GetProperty("id").GetGuid() == publicStory.Id);
    }

    [Fact]
    public async Task Story_view_is_distinct_and_viewer_details_are_owner_only()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true);
        var owner = EngagementApiTests.User();
        var viewer = EngagementApiTests.User();
        db.Users.AddRange(owner, viewer);
        var story = Story(owner.Id);
        db.Stories.Add(story);
        await db.SaveChangesAsync();

        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(client, viewer.Id, HttpMethod.Put, $"/api/stories/{story.Id:D}/views/me")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(client, viewer.Id, HttpMethod.Put, $"/api/stories/{story.Id:D}/views/me")).StatusCode);
        await using (var verify = fixture.CreateContext(true))
            Assert.Equal(1, await verify.StoryViews.CountAsync(item => item.StoryId == story.Id && item.ViewerId == viewer.Id));

        var viewed = await GetJsonAsync(client, viewer.Id, $"/api/stories/{story.Id:D}");
        Assert.True(viewed.GetProperty("hasViewed").GetBoolean());
        Assert.Equal(1, viewed.GetProperty("viewerCount").GetInt32());
        var viewers = await GetJsonAsync(client, owner.Id, $"/api/stories/{story.Id:D}/viewers");
        var viewerRow = Assert.Single(viewers.GetProperty("items").EnumerateArray());
        Assert.Equal(viewer.Id, viewerRow.GetProperty("userId").GetGuid());
        using (var forbidden = await SendAsync(client, viewer.Id, HttpMethod.Get, $"/api/stories/{story.Id:D}/viewers"))
            Assert.Equal(HttpStatusCode.NotFound, forbidden.StatusCode);
    }

    [Fact]
    public async Task Expired_stories_are_hidden_at_the_utc_boundary_and_cannot_be_viewed()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true);
        var owner = EngagementApiTests.User();
        var viewer = EngagementApiTests.User();
        db.Users.AddRange(owner, viewer);
        var expired = Story(owner.Id);
        expired.CreatedAtUtc = DateTime.UtcNow.AddHours(-25);
        expired.ExpiresAtUtc = DateTime.UtcNow.AddMilliseconds(-250);
        db.Stories.Add(expired);
        await db.SaveChangesAsync();

        using (var read = await SendAsync(client, owner.Id, HttpMethod.Get, $"/api/stories/{expired.Id:D}"))
            Assert.Equal(HttpStatusCode.NotFound, read.StatusCode);
        using (var view = await SendAsync(client, viewer.Id, HttpMethod.Put, $"/api/stories/{expired.Id:D}/views/me"))
            Assert.Equal(HttpStatusCode.NotFound, view.StatusCode);
        var page = await GetJsonAsync(client, owner.Id, "/api/stories");
        Assert.DoesNotContain(page.GetProperty("items").EnumerateArray(), item => item.GetProperty("id").GetGuid() == expired.Id);
        using (var viewers = await SendAsync(client, owner.Id, HttpMethod.Get, $"/api/stories/{expired.Id:D}/viewers"))
            Assert.Equal(HttpStatusCode.NotFound, viewers.StatusCode);
    }

    private ApiTestFactory Factory() => new(fixture.Database(true).ConnectionString);

    private static Story Story(Guid ownerId)
    {
        var created = DateTime.UtcNow.AddMinutes(-1);
        return new Story { Id = Guid.NewGuid(), UserId = ownerId, CreatedAtUtc = created, ExpiresAtUtc = created.AddHours(24) };
    }

    private static async Task<HttpResponseMessage> UploadAsync(HttpClient client, Guid? caller, byte[] bytes,
        string contentType, string field)
    {
        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        form.Add(file, field, "story.bin");
        using var request = caller is Guid id
            ? ApiTestFactory.AuthorizedRequest(HttpMethod.Post, "/api/stories", ApiTestFactory.Token(subject: id.ToString()))
            : new HttpRequestMessage(HttpMethod.Post, "/api/stories");
        request.Content = form;
        return await client.SendAsync(request);
    }

    private static Task<HttpResponseMessage> SendAsync(HttpClient client, Guid caller, HttpMethod method, string path)
    {
        var request = ApiTestFactory.AuthorizedRequest(method, path, ApiTestFactory.Token(subject: caller.ToString()));
        return client.SendAsync(request);
    }

    private static async Task<JsonElement> GetJsonAsync(HttpClient client, Guid caller, string path)
    {
        using var response = await SendAsync(client, caller, HttpMethod.Get, path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).Clone();
    }
}
