using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using SocialWorld.Infrastructure.Identity;
using SocialWorld.Infrastructure.Persistence;
using SocialWorld.Infrastructure.Persistence.Engagement;
using SocialWorld.Infrastructure.Persistence.Follows;
using SocialWorld.Infrastructure.Persistence.Posts;
using SocialWorld.Infrastructure.Persistence.Privacy;
using Xunit;

namespace SocialWorld.IntegrationTests;

[Collection(SqlServerCollection.Name)]
public sealed class ExploreApiTests(SqlServerFixture fixture)
{
    [Fact]
    public async Task Explore_requires_an_existing_active_account()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true);
        var user = User();
        user.IsSuspended = true;
        db.Users.Add(user);
        await db.SaveChangesAsync();
        foreach (var caller in new Guid?[] { null, Guid.NewGuid(), user.Id })
            await StatusAsync(client, caller, "/api/explore", HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData("?limit=0", "limit")]
    [InlineData("?limit=51", "limit")]
    [InlineData("?limit=abc", "limit")]
    [InlineData("?cursor=", "cursor")]
    [InlineData("?cursor=invalid", "cursor")]
    public async Task Invalid_explore_inputs_return_safe_field_errors(string query, string field)
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true);
        var viewer = User();
        db.Users.Add(viewer);
        await db.SaveChangesAsync();
        using var request = Request(viewer.Id, "/api/explore" + query);
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(problem.GetProperty("errors").TryGetProperty(field, out _));
        Assert.DoesNotContain("SELECT ", problem.GetRawText(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Popular_posts_rank_by_likes_and_exclude_private_blocked_and_archived()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true);
        var viewer = User();
        var publicAuthor = User();
        var privateAuthor = User();
        var blockedAuthor = User();
        var likers = Enumerable.Range(0, 5).Select(_ => User()).ToArray();
        db.Users.AddRange([viewer, publicAuthor, privateAuthor, blockedAuthor, .. likers]);
        db.UserSettings.Add(new UserSettings { UserId = privateAuthor.Id, IsPrivate = true });
        db.UserBlocks.Add(new UserBlock { BlockerId = viewer.Id, BlockedId = blockedAuthor.Id, CreatedAtUtc = DateTime.UtcNow });
        var hot = Post(publicAuthor.Id, "Hot public post");
        var warm = Post(publicAuthor.Id, "Warm public post");
        var privatePost = Post(privateAuthor.Id, "Private post");
        var blockedPost = Post(blockedAuthor.Id, "Blocked post");
        var archived = Post(publicAuthor.Id, "Archived post");
        archived.ArchivedAtUtc = DateTime.UtcNow;
        var filler = Enumerable.Range(0, 70).Select(index => Post(publicAuthor.Id, "Explore filler " + index)).ToArray();
        db.Posts.AddRange([hot, warm, privatePost, blockedPost, archived, .. filler]);
        foreach (var liker in likers)
            db.PostLikes.Add(new PostLike { UserId = liker.Id, PostId = hot.Id, CreatedAtUtc = DateTime.UtcNow });
        foreach (var liker in likers.Take(2))
            db.PostLikes.Add(new PostLike { UserId = liker.Id, PostId = warm.Id, CreatedAtUtc = DateTime.UtcNow });
        await db.SaveChangesAsync();

        var page = await GetAsync(client, viewer.Id, "/api/explore?limit=20");
        var posts = page.GetProperty("posts").EnumerateArray().Select(item => item.GetProperty("id").GetGuid()).ToArray();
        Assert.Equal(hot.Id, posts[0]);
        Assert.Equal(warm.Id, posts[1]);
        Assert.DoesNotContain(privatePost.Id, posts);
        Assert.DoesNotContain(blockedPost.Id, posts);
        Assert.DoesNotContain(archived.Id, posts);
        Assert.Contains(page.GetProperty("suggestions").EnumerateArray(),
            item => item.GetProperty("userId").GetGuid() == publicAuthor.Id
                && item.GetProperty("recentPublicPostCount").GetInt32() >= 72);
        Assert.DoesNotContain(page.GetProperty("suggestions").EnumerateArray(),
            item => item.GetProperty("userId").GetGuid() is var id
                && (id == privateAuthor.Id || id == blockedAuthor.Id || id == viewer.Id));
    }

    [Fact]
    public async Task Trends_use_public_recent_associations_and_pagination_hides_side_panels()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true);
        var token = Guid.NewGuid().ToString("N")[..8];
        var viewer = User();
        var author = User();
        var likers = Enumerable.Range(0, 4).Select(_ => User()).ToArray();
        db.Users.AddRange([viewer, author, .. likers]);
        var first = Post(author.Id, "First " + token);
        var second = Post(author.Id, "Second " + token);
        var trendPosts = Enumerable.Range(0, 70).Select(index => Post(author.Id, "Trend " + token + " " + index)).ToArray();
        db.Posts.AddRange([first, second, .. trendPosts]);
        foreach (var liker in likers)
        {
            db.PostLikes.Add(new PostLike { UserId = liker.Id, PostId = first.Id, CreatedAtUtc = DateTime.UtcNow });
            db.PostLikes.Add(new PostLike { UserId = liker.Id, PostId = second.Id, CreatedAtUtc = DateTime.UtcNow });
        }
        var sunrise = Tag("Sunrise_" + token);
        var quiet = Tag("Quiet_" + token);
        db.Hashtags.AddRange(sunrise, quiet);
        foreach (var post in trendPosts.Append(first).Append(second))
            db.PostHashtags.Add(new PostHashtag { PostId = post.Id, HashtagId = sunrise.Id });
        foreach (var post in trendPosts.Take(60).Append(first))
            db.PostHashtags.Add(new PostHashtag { PostId = post.Id, HashtagId = quiet.Id });
        await db.SaveChangesAsync();

        var firstPage = await GetAsync(client, viewer.Id, "/api/explore?limit=1");
        var tags = firstPage.GetProperty("hashtags").EnumerateArray()
            .Select(item => (Name: item.GetProperty("name").GetString()!, Count: item.GetProperty("postCount").GetInt32()))
            .ToArray();
        Assert.Contains(tags, tag => tag.Name == sunrise.Name && tag.Count == 72);
        Assert.Contains(tags, tag => tag.Name == quiet.Name && tag.Count == 61);
        Assert.True(Array.FindIndex(tags, tag => tag.Name == sunrise.Name)
            < Array.FindIndex(tags, tag => tag.Name == quiet.Name));
        Assert.True(firstPage.GetProperty("hasMore").GetBoolean());
        var next = firstPage.GetProperty("nextCursor").GetString();
        Assert.False(string.IsNullOrWhiteSpace(next));

        var secondPage = await GetAsync(client, viewer.Id, "/api/explore?limit=1&cursor=" + Uri.EscapeDataString(next!));
        Assert.Empty(secondPage.GetProperty("hashtags").EnumerateArray());
        Assert.Empty(secondPage.GetProperty("suggestions").EnumerateArray());
        Assert.Single(secondPage.GetProperty("posts").EnumerateArray());
        await StatusAsync(client, viewer.Id, "/api/explore?limit=2&cursor=" + Uri.EscapeDataString(next!), HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Owner_and_accepted_follower_still_cannot_see_private_posts_in_explore()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true);
        var owner = User();
        var follower = User();
        db.Users.AddRange(owner, follower);
        db.UserSettings.Add(new UserSettings { UserId = owner.Id, IsPrivate = true });
        db.UserFollows.Add(new UserFollow { FollowerId = follower.Id, FollowedId = owner.Id, CreatedAtUtc = DateTime.UtcNow });
        var post = Post(owner.Id, "Only for followers");
        db.Posts.Add(post);
        await db.SaveChangesAsync();

        foreach (var viewer in new[] { owner.Id, follower.Id })
        {
            var page = await GetAsync(client, viewer, "/api/explore");
            var ids = page.GetProperty("posts").EnumerateArray().Select(item => item.GetProperty("id").GetGuid());
            Assert.DoesNotContain(post.Id, ids);
        }
    }

    private ApiTestFactory Factory() => new(fixture.Database(true).ConnectionString);
    private static ApplicationUser User() => EngagementApiTests.User();
    private static Post Post(Guid author, string caption)
    {
        var post = EngagementApiTests.Post(author);
        post.Caption = caption;
        return post;
    }

    private static Hashtag Tag(string name) => new()
    {
        Id = Guid.NewGuid(),
        Name = name.Normalize(NormalizationForm.FormKC),
        NormalizedName = name.Normalize(NormalizationForm.FormKC).ToUpperInvariant(),
        CreatedAtUtc = DateTime.UtcNow
    };

    private static HttpRequestMessage Request(Guid? viewer, string path) =>
        viewer is Guid user
            ? ApiTestFactory.AuthorizedRequest(HttpMethod.Get, path, ApiTestFactory.Token(subject: user.ToString()))
            : new HttpRequestMessage(HttpMethod.Get, path);

    private static async Task<JsonElement> GetAsync(HttpClient client, Guid viewer, string path)
    {
        using var request = Request(viewer, path);
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task StatusAsync(HttpClient client, Guid? viewer, string path, HttpStatusCode expected)
    {
        using var request = Request(viewer, path);
        using var response = await client.SendAsync(request);
        Assert.Equal(expected, response.StatusCode);
    }
}
