using System.Collections.Concurrent;
using System.Data.Common;
using System.Data.SqlTypes;
using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using SocialWorld.Api.Follows;
using SocialWorld.Api.Posts;
using SocialWorld.Infrastructure.Identity;
using SocialWorld.Infrastructure.Persistence;
using SocialWorld.Infrastructure.Persistence.Follows;
using SocialWorld.Infrastructure.Persistence.Posts;
using SocialWorld.Infrastructure.Persistence.Privacy;
using SocialWorld.Infrastructure.Persistence.Profiles;
using Xunit;

namespace SocialWorld.IntegrationTests;

[Collection(SqlServerCollection.Name)]
public sealed class FeedApiTests(SqlServerFixture fixture)
{
    [Fact]
    public async Task Feed_requires_authentication_and_an_active_existing_account()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        using var anonymous = await client.GetAsync("/api/feed");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        await using var db = fixture.CreateContext(true);
        var suspended = User();
        suspended.IsSuspended = true;
        db.Users.Add(suspended);
        await db.SaveChangesAsync();
        foreach (var id in new[] { suspended.Id, Guid.NewGuid() })
        {
            using var request = Request(id, "/api/feed");
            using var response = await client.SendAsync(request);
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }
    }

    [Theory]
    [InlineData("?limit=0", "limit")]
    [InlineData("?limit=51", "limit")]
    [InlineData("?limit=abc", "limit")]
    [InlineData("?cursor=", "cursor")]
    [InlineData("?cursor=%21%21", "cursor")]
    public async Task Invalid_paging_returns_safe_field_errors(string query, string field)
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true);
        var viewer = User();
        db.Users.Add(viewer);
        await db.SaveChangesAsync();
        using var request = Request(viewer.Id, "/api/feed" + query);
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
        var body = await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        Assert.True(body.GetProperty("errors").TryGetProperty(field, out _));
    }

    [Fact]
    public async Task Feed_contains_only_own_and_accepted_followed_visible_posts_and_safe_metadata()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true);
        var users = Enumerable.Range(0, 8).Select(_ => User()).ToArray();
        db.Users.AddRange(users);
        var viewer = users[0];
        users[6].IsSuspended = true;
        foreach (var author in users.Skip(1).Take(6))
            db.UserFollows.Add(new UserFollow { FollowerId = viewer.Id, FollowedId = author.Id, CreatedAtUtc = DateTime.UtcNow });
        db.UserSettings.Add(new UserSettings { UserId = users[2].Id, IsPrivate = true });
        db.UserBlocks.AddRange(
            new UserBlock { BlockerId = viewer.Id, BlockedId = users[4].Id, CreatedAtUtc = DateTime.UtcNow },
            new UserBlock { BlockerId = users[5].Id, BlockedId = viewer.Id, CreatedAtUtc = DateTime.UtcNow });
        var posts = users.Select(user => Post(user.Id)).ToArray();
        db.Posts.AddRange(posts);
        posts[3].ArchivedAtUtc = DateTime.UtcNow;
        var archivedOwn = Post(viewer.Id);
        archivedOwn.ArchivedAtUtc = DateTime.UtcNow;
        var deleted = Post(users[1].Id);
        deleted.DeletedAtUtc = DateTime.UtcNow;
        db.Posts.AddRange(archivedOwn, deleted);
        var asset = new MediaAsset { Id = Guid.NewGuid(), OwnerUserId = viewer.Id, StorageKey = "feed/" + Guid.NewGuid().ToString("N"),
            ContentType = "image/png", ByteLength = 24, Width = 1, Height = 1, ProcessingStatus = MediaProcessingStatus.Finalized, CreatedAtUtc = DateTime.UtcNow };
        db.MediaAssets.Add(asset);
        db.PostMedia.Add(new PostMedia { Id = Guid.NewGuid(), PostId = posts[0].Id, AssetId = asset.Id, Position = 0, AltText = "A feed photo", CreatedAtUtc = DateTime.UtcNow });
        db.PostUserTags.AddRange(
            new PostUserTag { PostId = posts[0].Id, TaggedUserId = users[1].Id, CreatedAtUtc = DateTime.UtcNow },
            new PostUserTag { PostId = posts[0].Id, TaggedUserId = users[4].Id, CreatedAtUtc = DateTime.UtcNow },
            new PostUserTag { PostId = posts[0].Id, TaggedUserId = users[6].Id, CreatedAtUtc = DateTime.UtcNow });
        await db.SaveChangesAsync();

        var page = await ReadAsync(client, viewer.Id);
        Assert.Equal(posts.Take(3).Select(post => post.Id).OrderBy(id => id), page.Items.Select(item => item.Id).OrderBy(id => id));
        Assert.False(page.HasMore);
        Assert.Null(page.NextCursor);
        var own = Assert.Single(page.Items, item => item.UserId == viewer.Id);
        Assert.Equal($"/api/media/{asset.Id:D}", Assert.Single(own.Media).Url);
        Assert.Equal("A feed photo", Assert.Single(own.Media).AltText);
        Assert.Equal(users[1].Id, Assert.Single(own.UserTags).UserId);
        Assert.DoesNotContain(asset.StorageKey, System.Text.Json.JsonSerializer.Serialize(page));
    }

    [Fact]
    public async Task Keyset_uses_sql_guid_ties_and_survives_inserts_deletes_and_edits_between_pages()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true);
        var viewer = User();
        db.Users.Add(viewer);
        var when = new DateTime(2026, 11, 19, 8, 0, 0, DateTimeKind.Utc).AddTicks(1234567);
        var posts = Enumerable.Range(0, 7).Select(_ => Post(viewer.Id, when)).ToArray();
        db.Posts.AddRange(posts);
        await db.SaveChangesAsync();
        var expected = posts.OrderByDescending(post => new SqlGuid(post.Id)).Select(post => post.Id).ToArray();
        var first = await ReadAsync(client, viewer.Id, "?limit=2");
        Assert.Equal(expected.Take(2), first.Items.Select(item => item.Id));
        Assert.True(first.HasMore);
        Assert.NotNull(first.NextCursor);
        var inserted = Post(viewer.Id, when.AddSeconds(1));
        db.Posts.Add(inserted);
        var removed = posts.Single(post => post.Id == expected[3]);
        removed.DeletedAtUtc = when.AddSeconds(2);
        posts.Single(post => post.Id == expected[4]).Caption = "Edited caption";
        await db.SaveChangesAsync();

        var seen = first.Items.Select(item => item.Id).ToList();
        var next = first.NextCursor;
        while (next is not null)
        {
            var page = await ReadAsync(client, viewer.Id, "?limit=2&cursor=" + Uri.EscapeDataString(next));
            seen.AddRange(page.Items.Select(item => item.Id));
            Assert.True(seen.Count <= posts.Length);
            next = page.NextCursor;
        }
        Assert.Equal(expected.Where(id => id != removed.Id), seen);
        Assert.Equal(seen.Count, seen.Distinct().Count());
        Assert.Equal(inserted.Id, (await ReadAsync(client, viewer.Id)).Items[0].Id);
    }

    [Theory]
    [InlineData("unfollow")]
    [InlineData("block")]
    [InlineData("blocked-by")]
    [InlineData("suspend")]
    public async Task Next_page_rechecks_current_relationship_and_account_policy(string change)
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true);
        var viewer = User();
        var author = User();
        db.Users.AddRange(viewer, author);
        var follow = new UserFollow { FollowerId = viewer.Id, FollowedId = author.Id, CreatedAtUtc = DateTime.UtcNow };
        db.UserFollows.Add(follow);
        db.UserSettings.Add(new UserSettings { UserId = author.Id, IsPrivate = true });
        var when = DateTime.UtcNow;
        db.Posts.AddRange(Post(viewer.Id, when.AddDays(1)), Post(author.Id, when), Post(author.Id, when.AddDays(-1)));
        await db.SaveChangesAsync();
        var first = await ReadAsync(client, viewer.Id, "?limit=1");
        Assert.True(first.HasMore);
        switch (change)
        {
            case "unfollow": db.UserFollows.Remove(follow); break;
            case "block": db.UserBlocks.Add(new UserBlock { BlockerId = viewer.Id, BlockedId = author.Id, CreatedAtUtc = when }); break;
            case "blocked-by": db.UserBlocks.Add(new UserBlock { BlockerId = author.Id, BlockedId = viewer.Id, CreatedAtUtc = when }); break;
            case "suspend": author.IsSuspended = true; break;
        }
        await db.SaveChangesAsync();
        var page = await ReadAsync(client, viewer.Id, "?limit=1&cursor=" + first.NextCursor);
        Assert.Empty(page.Items);
        Assert.False(page.HasMore);
        Assert.Null(page.NextCursor);
    }

    [Fact]
    public async Task Pending_private_request_is_excluded_until_approved_and_cursors_are_scoped()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true);
        var viewer = User();
        var author = User();
        db.Users.AddRange(viewer, author);
        db.UserSettings.Add(new UserSettings { UserId = author.Id, IsPrivate = true });
        db.Posts.AddRange(Post(author.Id), Post(author.Id));
        await db.SaveChangesAsync();
        using var followRequest = Request(viewer.Id, $"/api/follows/{author.Id}", HttpMethod.Put);
        using var requested = await client.SendAsync(followRequest);
        Assert.Equal(HttpStatusCode.OK, requested.StatusCode);
        Assert.Empty((await ReadAsync(client, viewer.Id)).Items);
        var pending = await db.FollowRequests.SingleAsync(item => item.RequesterId == viewer.Id && item.TargetId == author.Id);
        using var approveRequest = Request(author.Id, $"/api/follow-requests/{pending.Id}/approve", HttpMethod.Post);
        using var approved = await client.SendAsync(approveRequest);
        Assert.Equal(HttpStatusCode.NoContent, approved.StatusCode);
        var page = await ReadAsync(client, viewer.Id, "?limit=1");
        Assert.Single(page.Items);
        Assert.True(page.HasMore);
        foreach (var path in new[] { "?limit=2&cursor=" + page.NextCursor, "?limit=1&cursor=" + page.NextCursor + "tampered" })
        {
            using var invalidRequest = Request(viewer.Id, "/api/feed" + path);
            using var invalid = await client.SendAsync(invalidRequest);
            Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        }
        using var otherRequest = Request(author.Id, "/api/feed?limit=1&cursor=" + page.NextCursor);
        using var other = await client.SendAsync(otherRequest);
        Assert.Equal(HttpStatusCode.BadRequest, other.StatusCode);
    }

    [Fact]
    public async Task Feed_is_bounded_and_uses_a_constant_number_of_sql_queries()
    {
        var capture = new CommandCapture();
        await using var factory = Factory(capture);
        using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true);
        var viewer = User();
        db.Users.Add(viewer);
        db.Posts.AddRange(Enumerable.Range(0, 55).Select(index => Post(viewer.Id, DateTime.UtcNow.AddSeconds(-index))));
        await db.SaveChangesAsync();
        capture.Commands.Clear();
        var small = await ReadAsync(client, viewer.Id, "?limit=1");
        Assert.Single(small.Items);
        var smallCount = capture.Commands.Count;
        capture.Commands.Clear();
        var large = await ReadAsync(client, viewer.Id, "?limit=50");
        Assert.Equal(50, large.Items.Count);
        Assert.True(large.HasMore);
        Assert.Equal(smallCount, capture.Commands.Count);
        Assert.Equal(5, capture.Commands.Count); // active account, keyset, media, hashtags, tags
        var keysetSql = Assert.Single(capture.Commands, command => command.Contains("FROM [Posts]", StringComparison.Ordinal));
        Assert.Contains("TOP(", keysetSql);
        Assert.Contains("ORDER BY", keysetSql);
        Assert.DoesNotContain("OFFSET", keysetSql);
        Assert.Equal(20, (await ReadAsync(client, viewer.Id)).Items.Count);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, false)]
    [InlineData(2, false)]
    [InlineData(3, true)]
    public async Task Lookahead_handles_empty_short_exact_and_overflow_pages(int count, bool hasMore)
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true);
        var viewer = User();
        db.Users.Add(viewer);
        db.Posts.AddRange(Enumerable.Range(0, count).Select(_ => Post(viewer.Id)));
        await db.SaveChangesAsync();
        var page = await ReadAsync(client, viewer.Id, "?limit=2");
        Assert.Equal(Math.Min(count, 2), page.Items.Count);
        Assert.Equal(hasMore, page.HasMore);
        Assert.Equal(hasMore, page.NextCursor is not null);
        if (page.NextCursor is not null)
            Assert.Single((await ReadAsync(client, viewer.Id, "?limit=2&cursor=" + page.NextCursor)).Items);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Both_install_paths_have_the_author_timestamp_and_guid_index(bool viaEf)
    {
        await using var connection = await fixture.OpenAsync(viaEf);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT c.name + CASE WHEN ic.is_descending_key = 1 THEN N' DESC' ELSE N' ASC' END
            FROM sys.indexes AS i
            JOIN sys.index_columns AS ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
            JOIN sys.columns AS c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
            WHERE i.object_id = OBJECT_ID(N'dbo.Posts') AND i.name = N'IX_Posts_UserId_CreatedAtUtc'
              AND ic.key_ordinal > 0
            ORDER BY ic.key_ordinal;
            """;
        await using var reader = await command.ExecuteReaderAsync();
        var keys = new List<string>();
        while (await reader.ReadAsync())
            keys.Add(reader.GetString(0));
        Assert.Equal(["UserId ASC", "CreatedAtUtc DESC", "Id DESC"], keys);
    }

    private ApiTestFactory Factory(DbCommandInterceptor? capture = null) => new(fixture.Database(true).ConnectionString, commands: capture);

    private static ApplicationUser User()
    {
        var name = "feed_" + Guid.NewGuid().ToString("N")[..20];
        return new ApplicationUser { Id = Guid.NewGuid(), UserName = name, NormalizedUserName = name.ToUpperInvariant(),
            DisplayName = "Feed User", Email = name + "@example.test", NormalizedEmail = (name + "@example.test").ToUpperInvariant(),
            EmailConfirmed = true, SecurityStamp = Guid.NewGuid().ToString(), CreatedAtUtc = DateTime.UtcNow };
    }

    private static Post Post(Guid userId, DateTime? when = null) => new()
    {
        Id = Guid.NewGuid(), UserId = userId, Caption = "A feed moment", Kind = PostKind.Image,
        CreatedAtUtc = when ?? DateTime.UtcNow, UpdatedAtUtc = when ?? DateTime.UtcNow
    };

    private static HttpRequestMessage Request(Guid viewer, string path, HttpMethod? method = null) =>
        ApiTestFactory.AuthorizedRequest(method ?? HttpMethod.Get, path, ApiTestFactory.Token(subject: viewer.ToString()));

    private static async Task<FollowPage<PostView>> ReadAsync(HttpClient client, Guid viewer, string query = "")
    {
        using var request = Request(viewer, "/api/feed" + query);
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("no-store", response.Headers.CacheControl!.ToString());
        return (await response.Content.ReadFromJsonAsync<FollowPage<PostView>>())!;
    }

    private sealed class CommandCapture : DbCommandInterceptor
    {
        public ConcurrentQueue<string> Commands { get; } = new();
        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command,
            CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            Commands.Enqueue(command.CommandText);
            return ValueTask.FromResult(result);
        }
    }
}
