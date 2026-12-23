using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using SocialWorld.Api.Engagement;
using SocialWorld.Api.Follows;
using SocialWorld.Api.Posts;
using SocialWorld.Infrastructure.Identity;
using SocialWorld.Infrastructure.Persistence;
using SocialWorld.Infrastructure.Persistence.Engagement;
using SocialWorld.Infrastructure.Persistence.Follows;
using SocialWorld.Infrastructure.Persistence.Posts;
using SocialWorld.Infrastructure.Persistence.Privacy;
using Xunit;

namespace SocialWorld.IntegrationTests;

[Collection(SqlServerCollection.Name)]
public sealed class EngagementApiTests(SqlServerFixture fixture)
{
    [Fact]
    public async Task Likes_saves_and_counts_are_idempotent_personal_and_private()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true);
        var first = User(); var second = User(); var post = Post(first.Id);
        db.Users.AddRange(first, second); db.Posts.Add(post); await db.SaveChangesAsync();
        foreach (var id in new[] { first.Id, second.Id })
            for (var attempt = 0; attempt < 2; attempt++)
            {
                await StatusAsync(client, id, HttpMethod.Put, $"/api/posts/{post.Id}/likes/me", 204);
                await StatusAsync(client, id, HttpMethod.Put, $"/api/posts/{post.Id}/saved/me", 204);
            }
        Assert.Equal(2, await db.PostLikes.CountAsync(row => row.PostId == post.Id));
        Assert.Equal(2, await db.SavedPosts.CountAsync(row => row.PostId == post.Id));
        var summary = await GetAsync<PostEngagement>(client, first.Id, $"/api/posts/{post.Id}/engagement");
        Assert.Equal(new PostEngagement(2, 0, true, true), summary);
        var likes = await GetAsync<FollowPage<LikerView>>(client, first.Id, $"/api/posts/{post.Id}/likes");
        Assert.Equal(2, likes.Items.Count);
        for (var attempt = 0; attempt < 2; attempt++)
            await StatusAsync(client, first.Id, HttpMethod.Delete, $"/api/posts/{post.Id}/likes/me", 204);
        Assert.Equal(new PostEngagement(1, 0, false, true), await GetAsync<PostEngagement>(client, first.Id, $"/api/posts/{post.Id}/engagement"));
        Assert.Single((await GetAsync<FollowPage<PostView>>(client, second.Id, "/api/saved")).Items);
        await StatusAsync(client, first.Id, HttpMethod.Delete, $"/api/posts/{post.Id}/saved/me", 204);
        Assert.Empty((await GetAsync<FollowPage<PostView>>(client, first.Id, "/api/saved?userId=" + second.Id)).Items);
        Assert.Single((await GetAsync<FollowPage<PostView>>(client, second.Id, "/api/saved")).Items);
        var view = await GetAsync<PostView>(client, second.Id, $"/api/posts/{post.Id}");
        Assert.True(view.Engagement!.IsLiked); Assert.True(view.Engagement.IsSaved);
        var feed = await GetAsync<FollowPage<PostView>>(client, first.Id, "/api/feed");
        Assert.Equal(1, Assert.Single(feed.Items).Engagement!.LikeCount);
    }

    [Theory]
    [InlineData("likes")]
    [InlineData("saved")]
    [InlineData("comment-likes")]
    public async Task Concurrent_duplicate_associations_create_one_row(string kind)
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true);
        var user = User(); var post = Post(user.Id);
        var comment = new Comment { Id = Guid.NewGuid(), UserId = user.Id, PostId = post.Id, Body = "Race", CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow };
        db.Users.Add(user); db.Posts.Add(post); db.Comments.Add(comment); await db.SaveChangesAsync();
        var path = kind == "comment-likes" ? $"/api/comments/{comment.Id}/likes/me" : $"/api/posts/{post.Id}/{kind}/me";
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = Enumerable.Range(0, 6).Select(async _ => { await start.Task; return await StatusAsync(client, user.Id, HttpMethod.Put, path, 204); }).ToArray();
        start.SetResult(); await Task.WhenAll(calls);
        var count = kind switch
        {
            "likes" => await db.PostLikes.CountAsync(row => row.PostId == post.Id),
            "saved" => await db.SavedPosts.CountAsync(row => row.PostId == post.Id),
            _ => await db.CommentLikes.CountAsync(row => row.CommentId == comment.Id)
        };
        Assert.Equal(1, count);
        await StatusAsync(client, user.Id, HttpMethod.Delete, path, 204);
        await StatusAsync(client, user.Id, HttpMethod.Delete, path, 204);
    }

    [Fact]
    public async Task Comments_enforce_ownership_versions_same_post_replies_and_content_free_tombstones()
    {
        await using var factory = Factory(); using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true);
        var owner = User(); var other = User(); var post = Post(owner.Id); var another = Post(owner.Id);
        db.Users.AddRange(owner, other); db.Posts.AddRange(post, another); await db.SaveChangesAsync();
        var root = await CreateAsync(client, owner.Id, post.Id, "  Original comment  ");
        Assert.Equal("Original comment", root.Body); Assert.NotNull(root.Version);
        await StatusAsync(client, other.Id, HttpMethod.Patch, $"/api/comments/{root.Id}", 404, new { body = "Not mine" }, root.Version);
        await StatusAsync(client, other.Id, HttpMethod.Delete, $"/api/comments/{root.Id}", 404);
        await StatusAsync(client, owner.Id, HttpMethod.Patch, $"/api/comments/{root.Id}", 428, new { body = "Updated" });
        await StatusAsync(client, owner.Id, HttpMethod.Patch, $"/api/comments/{root.Id}", 412, new { body = "Updated" }, "invalid");
        using var edit = Request(owner.Id, HttpMethod.Patch, $"/api/comments/{root.Id}", new { body = "Updated" }, root.Version);
        using var edited = await client.SendAsync(edit); Assert.Equal(HttpStatusCode.OK, edited.StatusCode);
        var changed = (await edited.Content.ReadFromJsonAsync<CommentView>())!; Assert.NotEqual(root.Version, changed.Version);
        await StatusAsync(client, owner.Id, HttpMethod.Patch, $"/api/comments/{root.Id}", 412, new { body = "Stale" }, root.Version);
        await StatusAsync(client, other.Id, HttpMethod.Post, $"/api/posts/{another.Id}/comments", 400, new { body = "Wrong post", parentCommentId = root.Id });
        var reply = await CreateAsync(client, other.Id, post.Id, "A reply", root.Id);
        await StatusAsync(client, other.Id, HttpMethod.Post, $"/api/posts/{post.Id}/comments", 400, new { body = "Too deep", parentCommentId = reply.Id });
        await StatusAsync(client, other.Id, HttpMethod.Put, $"/api/comments/{root.Id}/likes/me", 204);
        var page = await GetAsync<FollowPage<CommentView>>(client, other.Id, $"/api/posts/{post.Id}/comments");
        Assert.Equal(1, Assert.Single(page.Items, item => item.Id == root.Id).LikeCount);
        await StatusAsync(client, owner.Id, HttpMethod.Delete, $"/api/comments/{root.Id}", 204);
        page = await GetAsync<FollowPage<CommentView>>(client, other.Id, $"/api/posts/{post.Id}/comments");
        var tombstone = Assert.Single(page.Items, item => item.Id == root.Id);
        Assert.True(tombstone.IsDeleted); Assert.Null(tombstone.Body); Assert.Null(tombstone.UserId); Assert.Null(tombstone.Username); Assert.Null(tombstone.Version);
        Assert.False(tombstone.IsLiked); Assert.Equal(0, tombstone.LikeCount);
        Assert.Equal(reply.Id, Assert.Single(page.Items, item => !item.IsDeleted).Id);
        Assert.Equal(1, (await GetAsync<PostEngagement>(client, other.Id, $"/api/posts/{post.Id}/engagement")).CommentCount);
        await db.Entry(await db.Comments.SingleAsync(row => row.Id == root.Id)).ReloadAsync();
        Assert.Equal("", (await db.Comments.SingleAsync(row => row.Id == root.Id)).Body);
        await StatusAsync(client, owner.Id, HttpMethod.Patch, $"/api/comments/{root.Id}", 404, new { body = "Cannot restore" }, changed.Version);
        await StatusAsync(client, other.Id, HttpMethod.Put, $"/api/comments/{root.Id}/likes/me", 404);
        await StatusAsync(client, other.Id, HttpMethod.Delete, $"/api/comments/{reply.Id}", 204);
        Assert.Empty((await GetAsync<FollowPage<CommentView>>(client, owner.Id, $"/api/posts/{post.Id}/comments")).Items);
    }

    [Fact]
    public async Task Concurrent_edits_with_one_version_have_exactly_one_winner()
    {
        await using var factory = Factory(); using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true); var user = User(); var post = Post(user.Id);
        db.Users.Add(user); db.Posts.Add(post); await db.SaveChangesAsync();
        var comment = await CreateAsync(client, user.Id, post.Id, "Before race");
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var tasks = Enumerable.Range(0, 4).Select(async index =>
        {
            await start.Task;
            using var request = Request(user.Id, HttpMethod.Patch, $"/api/comments/{comment.Id}", new { body = "Edit " + index }, comment.Version);
            using var response = await client.SendAsync(request); return response.StatusCode;
        }).ToArray();
        start.SetResult(); var results = await Task.WhenAll(tasks);
        Assert.Equal(1, results.Count(status => status == HttpStatusCode.OK));
        Assert.Equal(3, results.Count(status => status == HttpStatusCode.PreconditionFailed));
    }

    [Theory]
    [InlineData("private")]
    [InlineData("block")]
    [InlineData("blocked-by")]
    [InlineData("suspend")]
    [InlineData("archive")]
    [InlineData("delete")]
    public async Task Current_post_visibility_applies_to_all_interactions_and_saved_results(string state)
    {
        await using var factory = Factory(); using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true);
        var owner = User(); var viewer = User(); var post = Post(owner.Id);
        db.Users.AddRange(owner, viewer); db.Posts.Add(post); await db.SaveChangesAsync();
        var comment = await CreateAsync(client, viewer.Id, post.Id, "Existing comment");
        await StatusAsync(client, viewer.Id, HttpMethod.Put, $"/api/posts/{post.Id}/saved/me", 204);
        switch (state)
        {
            case "private": db.UserSettings.Add(new UserSettings { UserId = owner.Id, IsPrivate = true }); break;
            case "block": db.UserBlocks.Add(new UserBlock { BlockerId = viewer.Id, BlockedId = owner.Id, CreatedAtUtc = DateTime.UtcNow }); break;
            case "blocked-by": db.UserBlocks.Add(new UserBlock { BlockerId = owner.Id, BlockedId = viewer.Id, CreatedAtUtc = DateTime.UtcNow }); break;
            case "suspend": owner.IsSuspended = true; break;
            case "archive": post.ArchivedAtUtc = DateTime.UtcNow; break;
            case "delete": post.DeletedAtUtc = DateTime.UtcNow; break;
        }
        await db.SaveChangesAsync();
        foreach (var suffix in new[] { "engagement", "likes", "comments" })
            await StatusAsync(client, viewer.Id, HttpMethod.Get, $"/api/posts/{post.Id}/{suffix}", 404);
        foreach (var suffix in new[] { "likes", "saved" })
            await StatusAsync(client, viewer.Id, HttpMethod.Put, $"/api/posts/{post.Id}/{suffix}/me", 404);
        await StatusAsync(client, viewer.Id, HttpMethod.Post, $"/api/posts/{post.Id}/comments", 404, new { body = "Hidden" });
        await StatusAsync(client, viewer.Id, HttpMethod.Put, $"/api/comments/{comment.Id}/likes/me", 404);
        await StatusAsync(client, viewer.Id, HttpMethod.Patch, $"/api/comments/{comment.Id}", 404, new { body = "Hidden edit" }, comment.Version);
        Assert.Empty((await GetAsync<FollowPage<PostView>>(client, viewer.Id, "/api/saved")).Items);
        await StatusAsync(client, viewer.Id, HttpMethod.Delete, $"/api/posts/{post.Id}/saved/me", 204);
    }

    [Fact]
    public async Task Blocked_and_suspended_participants_do_not_leak_through_counts_or_comment_bodies()
    {
        await using var factory = Factory(); using var client = factory.CreateHttpsClient(); await using var db = fixture.CreateContext(true);
        var viewer = User(); var blocked = User(); var suspended = User(); var post = Post(viewer.Id);
        db.Users.AddRange(viewer, blocked, suspended); db.Posts.Add(post); await db.SaveChangesAsync();
        var parent = await CreateAsync(client, blocked.Id, post.Id, "Blocked secret body");
        await CreateAsync(client, viewer.Id, post.Id, "Visible reply", parent.Id);
        await CreateAsync(client, suspended.Id, post.Id, "Suspended secret body");
        await StatusAsync(client, blocked.Id, HttpMethod.Put, $"/api/posts/{post.Id}/likes/me", 204);
        await StatusAsync(client, suspended.Id, HttpMethod.Put, $"/api/posts/{post.Id}/likes/me", 204);
        db.UserBlocks.Add(new UserBlock { BlockerId = blocked.Id, BlockedId = viewer.Id, CreatedAtUtc = DateTime.UtcNow });
        suspended.IsSuspended = true; await db.SaveChangesAsync();
        Assert.Equal(new PostEngagement(0, 1, false, false), await GetAsync<PostEngagement>(client, viewer.Id, $"/api/posts/{post.Id}/engagement"));
        Assert.Empty((await GetAsync<FollowPage<LikerView>>(client, viewer.Id, $"/api/posts/{post.Id}/likes")).Items);
        var comments = await GetAsync<FollowPage<CommentView>>(client, viewer.Id, $"/api/posts/{post.Id}/comments");
        Assert.Equal(2, comments.Items.Count);
        Assert.Null(Assert.Single(comments.Items, item => item.IsDeleted).UserId);
        Assert.DoesNotContain("secret", System.Text.Json.JsonSerializer.Serialize(comments), StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("oversized")]
    public async Task Invalid_comment_bodies_never_create_rows(string body)
    {
        await using var factory = Factory(); using var client = factory.CreateHttpsClient(); await using var db = fixture.CreateContext(true);
        var user = User(); var post = Post(user.Id); db.Users.Add(user); db.Posts.Add(post); await db.SaveChangesAsync();
        await StatusAsync(client, user.Id, HttpMethod.Post, $"/api/posts/{post.Id}/comments", 400, new { body = body == "oversized" ? new string('c', 2001) : body });
        Assert.False(await db.Comments.AnyAsync(row => row.PostId == post.Id));
    }

    [Theory]
    [InlineData("likes")]
    [InlineData("comments")]
    [InlineData("saved")]
    public async Task Pagination_is_bounded_stable_and_scoped_to_the_resource(string kind)
    {
        await using var factory = Factory(); using var client = factory.CreateHttpsClient(); await using var db = fixture.CreateContext(true);
        var user = User(); var post = Post(user.Id); var other = Post(user.Id);
        var actors = Enumerable.Range(0, 3).Select(_ => User()).ToArray(); db.Users.Add(user); db.Users.AddRange(actors); db.Posts.AddRange(post, other);
        var when = new DateTime(2026, 11, 19, 8, 30, 0, DateTimeKind.Utc).AddTicks(1234567);
        foreach (var actor in actors)
        {
            db.PostLikes.Add(new PostLike { UserId = actor.Id, PostId = post.Id, CreatedAtUtc = when });
            db.Comments.Add(new Comment { Id = Guid.NewGuid(), UserId = actor.Id, PostId = post.Id, Body = "Ordered", CreatedAtUtc = when, UpdatedAtUtc = when });
            var savedPost = Post(actor.Id); db.Posts.Add(savedPost); db.SavedPosts.Add(new SavedPost { UserId = user.Id, PostId = savedPost.Id, CreatedAtUtc = when });
        }
        await db.SaveChangesAsync();
        var path = kind == "saved" ? "/api/saved" : $"/api/posts/{post.Id}/{kind}";
        foreach (var query in new[] { "?limit=0", "?limit=51", "?cursor=", "?cursor=bad" }) await StatusAsync(client, user.Id, HttpMethod.Get, path + query, 400);
        var seen = new List<Guid>(); string? next = null;
        do
        {
            var page = await GetAsync<System.Text.Json.JsonElement>(client, user.Id, path + "?limit=1" + (next is null ? "" : "&cursor=" + next));
            var item = Assert.Single(page.GetProperty("items").EnumerateArray());
            seen.Add(item.GetProperty(kind == "likes" ? "userId" : "id").GetGuid());
            next = page.GetProperty("nextCursor").GetString();
            Assert.True(seen.Count <= 3);
            if (next is not null)
            {
                await StatusAsync(client, user.Id, HttpMethod.Get, path + "?limit=2&cursor=" + next, 400);
                var wrongPath = kind == "saved" ? $"/api/posts/{other.Id}/comments" : $"/api/posts/{other.Id}/{kind}";
                await StatusAsync(client, user.Id, HttpMethod.Get, wrongPath + "?limit=1&cursor=" + next, 400);
            }
        } while (next is not null);
        Assert.Equal(3, seen.Distinct().Count());
        Assert.Equal(seen.OrderByDescending(id => new System.Data.SqlTypes.SqlGuid(id)), seen);
    }

    [Fact]
    public async Task Anonymous_and_suspended_users_cannot_write_or_read_private_saved_lists()
    {
        await using var factory = Factory(); using var client = factory.CreateHttpsClient(); await using var db = fixture.CreateContext(true);
        var user = User(); var post = Post(user.Id); db.Users.Add(user); db.Posts.Add(post); await db.SaveChangesAsync();
        await StatusAsync(client, null, HttpMethod.Get, "/api/saved", 401);
        await StatusAsync(client, null, HttpMethod.Put, $"/api/posts/{post.Id}/likes/me", 401);
        await StatusAsync(client, null, HttpMethod.Post, $"/api/posts/{post.Id}/comments", 401, new { body = "Anonymous" });
        user.IsSuspended = true; await db.SaveChangesAsync();
        await StatusAsync(client, user.Id, HttpMethod.Get, "/api/saved", 401);
        await StatusAsync(client, user.Id, HttpMethod.Put, $"/api/posts/{post.Id}/likes/me", 401);
    }

    [Theory]
    [InlineData("block")]
    [InlineData("blocked-by")]
    [InlineData("suspend")]
    public async Task Replies_cannot_target_an_unavailable_comment_author(string state)
    {
        await using var factory = Factory(); using var client = factory.CreateHttpsClient(); await using var db = fixture.CreateContext(true);
        var viewer = User(); var author = User(); var post = Post(viewer.Id);
        db.Users.AddRange(viewer, author); db.Posts.Add(post); await db.SaveChangesAsync();
        var parent = await CreateAsync(client, author.Id, post.Id, "Private participant text");
        if (state == "suspend") author.IsSuspended = true;
        else db.UserBlocks.Add(new UserBlock { BlockerId = state == "block" ? viewer.Id : author.Id,
            BlockedId = state == "block" ? author.Id : viewer.Id, CreatedAtUtc = DateTime.UtcNow });
        await db.SaveChangesAsync();
        await StatusAsync(client, viewer.Id, HttpMethod.Post, $"/api/posts/{post.Id}/comments", 400, new { body = "Cannot reply", parentCommentId = parent.Id });
        Assert.Empty((await GetAsync<FollowPage<CommentView>>(client, viewer.Id, $"/api/posts/{post.Id}/comments")).Items);
    }

    [Fact]
    public async Task Edit_racing_delete_cannot_restore_a_deleted_body()
    {
        await using var factory = Factory(); using var client = factory.CreateHttpsClient(); await using var db = fixture.CreateContext(true);
        var user = User(); var post = Post(user.Id); db.Users.Add(user); db.Posts.Add(post); await db.SaveChangesAsync();
        var comment = await CreateAsync(client, user.Id, post.Id, "Before deletion");
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        async Task<HttpStatusCode> Send(HttpMethod method, object? body = null, string? version = null)
        {
            await start.Task; using var request = Request(user.Id, method, $"/api/comments/{comment.Id}", body, version);
            using var response = await client.SendAsync(request); return response.StatusCode;
        }
        var edit = Send(HttpMethod.Patch, new { body = "Racing edit" }, comment.Version); var delete = Send(HttpMethod.Delete);
        start.SetResult(); var results = await Task.WhenAll(edit, delete);
        Assert.Contains(results[0], new[] { HttpStatusCode.OK, HttpStatusCode.NotFound });
        Assert.Equal(HttpStatusCode.NoContent, results[1]);
        var row = await db.Comments.AsNoTracking().SingleAsync(item => item.Id == comment.Id);
        Assert.NotNull(row.DeletedAtUtc); Assert.Equal("", row.Body);
        Assert.Empty((await GetAsync<FollowPage<CommentView>>(client, user.Id, $"/api/posts/{post.Id}/comments")).Items);
    }

    [Fact]
    public async Task Accepted_private_follow_allows_interactions_until_unfollow()
    {
        await using var factory = Factory(); using var client = factory.CreateHttpsClient(); await using var db = fixture.CreateContext(true);
        var author = User(); var viewer = User(); var post = Post(author.Id);
        db.Users.AddRange(author, viewer); db.Posts.Add(post);
        var follow = new UserFollow { FollowerId = viewer.Id, FollowedId = author.Id, CreatedAtUtc = DateTime.UtcNow };
        db.UserFollows.Add(follow); db.UserSettings.Add(new UserSettings { UserId = author.Id, IsPrivate = true }); await db.SaveChangesAsync();
        await StatusAsync(client, viewer.Id, HttpMethod.Put, $"/api/posts/{post.Id}/likes/me", 204);
        await StatusAsync(client, viewer.Id, HttpMethod.Put, $"/api/posts/{post.Id}/saved/me", 204);
        await CreateAsync(client, viewer.Id, post.Id, "Accepted private comment");
        Assert.Single((await GetAsync<FollowPage<PostView>>(client, viewer.Id, "/api/saved")).Items);
        db.UserFollows.Remove(follow); await db.SaveChangesAsync();
        await StatusAsync(client, viewer.Id, HttpMethod.Get, $"/api/posts/{post.Id}/comments", 404);
        Assert.Empty((await GetAsync<FollowPage<PostView>>(client, viewer.Id, "/api/saved")).Items);
    }

    [Fact]
    public async Task Archived_owner_can_read_but_cannot_mutate_interactions()
    {
        await using var factory = Factory(); using var client = factory.CreateHttpsClient(); await using var db = fixture.CreateContext(true);
        var user = User(); var post = Post(user.Id); db.Users.Add(user); db.Posts.Add(post); await db.SaveChangesAsync();
        var comment = await CreateAsync(client, user.Id, post.Id, "Before archive");
        await StatusAsync(client, user.Id, HttpMethod.Put, $"/api/posts/{post.Id}/saved/me", 204);
        post.ArchivedAtUtc = DateTime.UtcNow; await db.SaveChangesAsync();
        Assert.Equal(1, (await GetAsync<PostEngagement>(client, user.Id, $"/api/posts/{post.Id}/engagement")).CommentCount);
        Assert.Single((await GetAsync<FollowPage<CommentView>>(client, user.Id, $"/api/posts/{post.Id}/comments")).Items);
        await StatusAsync(client, user.Id, HttpMethod.Put, $"/api/posts/{post.Id}/likes/me", 404);
        await StatusAsync(client, user.Id, HttpMethod.Patch, $"/api/comments/{comment.Id}", 404, new { body = "Hidden edit" }, comment.Version);
        await StatusAsync(client, user.Id, HttpMethod.Delete, $"/api/comments/{comment.Id}", 404);
        Assert.Empty((await GetAsync<FollowPage<PostView>>(client, user.Id, "/api/saved")).Items);
        await StatusAsync(client, user.Id, HttpMethod.Delete, $"/api/posts/{post.Id}/saved/me", 204);
    }

    [Fact]
    public async Task Concurrent_block_and_like_finish_without_exposing_blocked_content()
    {
        await using var factory = Factory(); using var client = factory.CreateHttpsClient(); await using var db = fixture.CreateContext(true);
        var author = User(); var viewer = User(); var post = Post(author.Id);
        db.Users.AddRange(author, viewer); db.Posts.Add(post); await db.SaveChangesAsync();
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        async Task<HttpStatusCode> Send(string path)
        {
            await start.Task; using var request = Request(viewer.Id, HttpMethod.Put, path);
            using var response = await client.SendAsync(request); return response.StatusCode;
        }
        var like = Send($"/api/posts/{post.Id}/likes/me"); var block = Send($"/api/blocks/{author.Id}");
        start.SetResult(); var results = await Task.WhenAll(like, block);
        Assert.Contains(results[0], new[] { HttpStatusCode.NoContent, HttpStatusCode.NotFound, HttpStatusCode.Conflict });
        Assert.Equal(HttpStatusCode.NoContent, results[1]);
        await StatusAsync(client, viewer.Id, HttpMethod.Get, $"/api/posts/{post.Id}/engagement", 404);
        await StatusAsync(client, viewer.Id, HttpMethod.Put, $"/api/posts/{post.Id}/likes/me", 404);
    }

    private ApiTestFactory Factory() => new(fixture.Database(true).ConnectionString);
    internal static ApplicationUser User()
    {
        var name = "eng_" + Guid.NewGuid().ToString("N")[..20];
        return new ApplicationUser { Id = Guid.NewGuid(), UserName = name, NormalizedUserName = name.ToUpperInvariant(), DisplayName = "Interaction User",
            Email = name + "@example.test", NormalizedEmail = (name + "@example.test").ToUpperInvariant(), EmailConfirmed = true,
            SecurityStamp = Guid.NewGuid().ToString(), CreatedAtUtc = DateTime.UtcNow };
    }
    internal static Post Post(Guid user) => new() { Id = Guid.NewGuid(), UserId = user, Caption = "An interaction post", CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow };
    private static HttpRequestMessage Request(Guid? user, HttpMethod method, string path, object? body = null, string? version = null)
    {
        var request = user is Guid id ? ApiTestFactory.AuthorizedRequest(method, path, ApiTestFactory.Token(subject: id.ToString())) : new HttpRequestMessage(method, path);
        if (body is not null) request.Content = JsonContent.Create(body);
        if (version is not null) request.Headers.TryAddWithoutValidation("If-Match", $"\"{version}\"");
        return request;
    }
    private static async Task<CommentView> CreateAsync(HttpClient client, Guid user, Guid post, string body, Guid? parent = null)
    {
        using var request = Request(user, HttpMethod.Post, $"/api/posts/{post}/comments", new { body, parentCommentId = parent });
        using var response = await client.SendAsync(request); Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<CommentView>())!;
    }
    private static async Task<int> StatusAsync(HttpClient client, Guid? user, HttpMethod method, string path, int status, object? body = null, string? version = null)
    {
        using var request = Request(user, method, path, body, version); using var response = await client.SendAsync(request);
        Assert.Equal(status, (int)response.StatusCode); return (int)response.StatusCode;
    }
    private static async Task<T> GetAsync<T>(HttpClient client, Guid user, string path)
    {
        using var request = Request(user, HttpMethod.Get, path); using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode); return (await response.Content.ReadFromJsonAsync<T>())!;
    }
}
