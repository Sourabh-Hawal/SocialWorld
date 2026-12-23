using System.Collections.Concurrent;
using System.Data.Common;
using System.Data.SqlTypes;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using SocialWorld.Infrastructure.Identity;
using SocialWorld.Infrastructure.Persistence;
using SocialWorld.Infrastructure.Persistence.Follows;
using SocialWorld.Infrastructure.Persistence.Posts;
using SocialWorld.Infrastructure.Persistence.Privacy;
using SocialWorld.Infrastructure.Persistence.Profiles;
using Xunit;

namespace SocialWorld.IntegrationTests;

[Collection(SqlServerCollection.Name)]
public sealed class SearchApiTests(SqlServerFixture fixture)
{
    [Theory]
    [InlineData("/api/search?q=hello")]
    [InlineData("/api/hashtags/hello/posts")]
    public async Task Discovery_requires_an_existing_active_account(string path)
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true);
        var user = User(); user.IsSuspended = true; db.Users.Add(user); await db.SaveChangesAsync();
        foreach (var caller in new Guid?[] { null, Guid.NewGuid(), user.Id })
            await StatusAsync(client, caller, path, HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData("", "q")]
    [InlineData("?q=", "q")]
    [InlineData("?q=%20%20", "q")]
    [InlineData("?q=a", "q")]
    [InlineData("?q=oversized", "q")]
    [InlineData("?q=hello&type=unknown", "type")]
    [InlineData("?q=hello&limit=0", "limit")]
    [InlineData("?q=hello&limit=51", "limit")]
    [InlineData("?q=hello&limit=abc", "limit")]
    [InlineData("?q=hello&cursor=", "cursor")]
    [InlineData("?q=hello&cursor=invalid", "cursor")]
    public async Task Invalid_search_inputs_return_safe_field_errors(string query, string field)
    {
        await using var factory = Factory(); using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true); var viewer = User(); db.Users.Add(viewer); await db.SaveChangesAsync();
        if (query == "?q=oversized") query = "?q=" + new string('x', 81);
        using var request = Request(viewer.Id, "/api/search" + query); using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(problem.GetProperty("errors").TryGetProperty(field, out _));
        Assert.DoesNotContain("SELECT ", problem.GetRawText(), StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("bad-tag")]
    [InlineData("%23")]
    [InlineData("oversized")]
    [InlineData("%CC%81start")]
    public async Task Invalid_hashtag_routes_are_rejected(string name)
    {
        await using var factory = Factory(); using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true); var viewer = User(); db.Users.Add(viewer); await db.SaveChangesAsync();
        if (name == "oversized") name = new string('x', 101);
        await StatusAsync(client, viewer.Id, "/api/hashtags/" + name + "/posts", HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task User_search_returns_only_safe_identity_and_excludes_both_blocks_and_suspension()
    {
        await using var factory = Factory(); using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true); var token = Token();
        var people = Enumerable.Range(0, 6).Select(_ => User(token + " Person")).ToArray();
        db.Users.AddRange(people); var viewer = people[0]; people[5].IsSuspended = true;
        db.UserSettings.Add(new UserSettings { UserId = people[2].Id, IsPrivate = true });
        db.UserBlocks.AddRange(Block(viewer.Id, people[3].Id), Block(people[4].Id, viewer.Id));
        db.UserProfiles.Add(new UserProfile { UserId = people[2].Id, Bio = "Sensitive profile biography", Website = "https://example.test/secret", UpdatedAtUtc = DateTime.UtcNow });
        await db.SaveChangesAsync();

        var page = await GetAsync(client, viewer.Id, SearchPath(token));
        Assert.Equal("users", page.GetProperty("type").GetString());
        Assert.Empty(Items(page, "hashtags")); Assert.Empty(Items(page, "posts"));
        var found = Items(page, "users");
        Assert.Equal(people.Take(3).Select(person => person.Id).Order(), found.Select(item => item.GetProperty("userId").GetGuid()).Order());
        foreach (var person in found)
        {
            Assert.Equal(new[] { "avatarUrl", "displayName", "isPrivate", "userId", "username" }, person.EnumerateObject().Select(property => property.Name).Order().ToArray());
            Assert.Equal(JsonValueKind.Null, person.GetProperty("avatarUrl").ValueKind);
        }
        Assert.True(Assert.Single(found, item => item.GetProperty("userId").GetGuid() == people[2].Id).GetProperty("isPrivate").GetBoolean());
        Assert.DoesNotContain("Sensitive profile", page.GetRawText(), StringComparison.Ordinal);
        Assert.DoesNotContain("@example.test", page.GetRawText(), StringComparison.Ordinal);
        var username = await GetAsync(client, viewer.Id, SearchPath("@" + people[1].UserName));
        Assert.Equal(people[1].Id, Assert.Single(Items(username, "users")).GetProperty("userId").GetGuid());
    }

    [Fact]
    public async Task Posts_tags_and_counts_are_public_only_even_for_self_and_accepted_private_follows()
    {
        await using var factory = Factory(); using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true); var token = Token();
        var people = Enumerable.Range(0, 6).Select(_ => User()).ToArray(); db.Users.AddRange(people); var viewer = people[0];
        db.UserSettings.AddRange(new UserSettings { UserId = viewer.Id, IsPrivate = true }, new UserSettings { UserId = people[2].Id, IsPrivate = true });
        db.UserFollows.Add(new UserFollow { FollowerId = viewer.Id, FollowedId = people[2].Id, CreatedAtUtc = DateTime.UtcNow });
        db.UserBlocks.AddRange(Block(viewer.Id, people[3].Id), Block(people[4].Id, viewer.Id)); people[5].IsSuspended = true;
        var posts = people.Select(person => Post(person.Id, token + " caption")).ToList();
        var archived = Post(people[1].Id, token + " archived"); archived.ArchivedAtUtc = DateTime.UtcNow;
        var deleted = Post(people[1].Id, token + " deleted"); deleted.DeletedAtUtc = DateTime.UtcNow;
        posts.AddRange([archived, deleted]); db.Posts.AddRange(posts);
        var shared = Tag(token + "Café"); var secret = Tag(token + "Secret"); db.Hashtags.AddRange(shared, secret);
        foreach (var post in posts) Link(db, shared, post);
        Link(db, secret, posts[2]); await db.SaveChangesAsync();

        var found = await GetAsync(client, viewer.Id, SearchPath(token, "posts"));
        Assert.Equal(posts[1].Id, Assert.Single(Items(found, "posts")).GetProperty("id").GetGuid());
        Assert.Empty(Items(found, "users")); Assert.Empty(Items(found, "hashtags"));
        var tags = await GetAsync(client, viewer.Id, SearchPath(token, "hashtags"));
        var tag = Assert.Single(Items(tags, "hashtags")); Assert.Equal(shared.Name, tag.GetProperty("name").GetString()); Assert.Equal(1, tag.GetProperty("postCount").GetInt32());
        var tagged = await GetAsync(client, viewer.Id, TagPath(shared.Name));
        Assert.Equal(posts[1].Id, Assert.Single(Items(tagged)).GetProperty("id").GetGuid());
        foreach (var name in new[] { secret.Name, token + "Unknown" })
        {
            var empty = await GetAsync(client, viewer.Id, TagPath(name)); Assert.Empty(Items(empty));
            Assert.False(empty.GetProperty("hasMore").GetBoolean()); Assert.Equal(JsonValueKind.Null, empty.GetProperty("nextCursor").ValueKind);
        }
        Assert.Empty(Items(await GetAsync(client, viewer.Id, SearchPath(secret.Name, "hashtags")), "hashtags"));
    }

    [Theory]
    [InlineData("private")]
    [InlineData("block")]
    [InlineData("blocked-by")]
    [InlineData("suspend")]
    [InlineData("archive")]
    [InlineData("delete")]
    public async Task Every_page_rechecks_current_public_content_policy(string change)
    {
        await using var factory = Factory(); using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true); var token = Token(); var viewer = User(); var author = User();
        db.Users.AddRange(viewer, author); var posts = Enumerable.Range(0, 3).Select(_ => Post(author.Id, token + " content")).ToArray(); db.Posts.AddRange(posts);
        var tag = Tag(token); db.Hashtags.Add(tag); foreach (var post in posts) Link(db, tag, post); await db.SaveChangesAsync();
        var search = await GetAsync(client, viewer.Id, SearchPath(token, "posts", 1));
        var tagged = await GetAsync(client, viewer.Id, TagPath(token, 1));
        Assert.True(search.GetProperty("hasMore").GetBoolean()); Assert.True(tagged.GetProperty("hasMore").GetBoolean());
        switch (change)
        {
            case "private": db.UserSettings.Add(new UserSettings { UserId = author.Id, IsPrivate = true }); break;
            case "block": db.UserBlocks.Add(Block(viewer.Id, author.Id)); break;
            case "blocked-by": db.UserBlocks.Add(Block(author.Id, viewer.Id)); break;
            case "suspend": author.IsSuspended = true; break;
            case "archive": foreach (var post in posts) post.ArchivedAtUtc = DateTime.UtcNow; break;
            case "delete": foreach (var post in posts) post.DeletedAtUtc = DateTime.UtcNow; break;
        }
        await db.SaveChangesAsync();
        var nextSearch = await GetAsync(client, viewer.Id, SearchPath(token, "posts", 1, Cursor(search)));
        var nextTag = await GetAsync(client, viewer.Id, TagPath(token, 1, Cursor(tagged)));
        Assert.Empty(Items(nextSearch, "posts")); Assert.Empty(Items(nextTag));
        Assert.False(nextSearch.GetProperty("hasMore").GetBoolean()); Assert.False(nextTag.GetProperty("hasMore").GetBoolean());
        Assert.Empty(Items(await GetAsync(client, viewer.Id, SearchPath(token, "hashtags")), "hashtags"));
    }

    [Theory]
    [InlineData("users")]
    [InlineData("hashtags")]
    [InlineData("posts")]
    public async Task Search_keysets_use_sql_guid_ties_and_cannot_change_query_type_viewer_or_limit(string type)
    {
        await using var factory = Factory(); using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true); var token = Token(); var viewer = User(); var other = User(); db.Users.AddRange(viewer, other);
        var when = new DateTime(2026, 11, 20, 8, 0, 0, DateTimeKind.Utc).AddTicks(1234567);
        var people = Enumerable.Range(0, 4).Select(_ => User(token)).ToArray(); foreach (var person in people) person.CreatedAtUtc = when; db.Users.AddRange(people);
        var posts = Enumerable.Range(0, 4).Select(_ => Post(viewer.Id, token, when)).ToArray(); db.Posts.AddRange(posts);
        var tags = Enumerable.Range(0, 4).Select(index => Tag(token + index, when)).ToArray(); db.Hashtags.AddRange(tags); foreach (var tag in tags) Link(db, tag, posts[0]); await db.SaveChangesAsync();
        var ids = type == "users" ? people.Select(person => person.Id) : type == "posts" ? posts.Select(post => post.Id) : tags.Select(tag => tag.Id);
        var expected = ids.OrderByDescending(id => new SqlGuid(id)).ToArray();
        var first = await GetAsync(client, viewer.Id, SearchPath(token, type, 1)); var cursor = Cursor(first); Assert.NotNull(cursor);
        foreach (var path in new[] { SearchPath(token + "changed", type, 1, cursor), SearchPath(token, type == "users" ? "posts" : "users", 1, cursor), SearchPath(token, type, 2, cursor), SearchPath(token, type, 1, cursor + "tampered"), TagPath(token, 1, cursor) })
            await StatusAsync(client, viewer.Id, path, HttpStatusCode.BadRequest);
        await StatusAsync(client, other.Id, SearchPath(token, type, 1, cursor), HttpStatusCode.BadRequest);

        var seen = new List<Guid>(); var page = first;
        do
        {
            var item = Assert.Single(Items(page, type));
            seen.Add(type == "hashtags" ? tags.Single(tag => tag.Name == item.GetProperty("name").GetString()).Id : item.GetProperty(type == "users" ? "userId" : "id").GetGuid());
            Assert.True(seen.Count <= 4); cursor = Cursor(page);
            if (cursor is null) break;
            page = await GetAsync(client, viewer.Id, SearchPath(token, type, 1, cursor));
        } while (true);
        Assert.Equal(expected, seen); Assert.Equal(4, seen.Distinct().Count());
    }

    [Fact]
    public async Task Hashtag_keysets_are_scoped_to_canonical_tag_route_and_support_unicode_equivalence()
    {
        await using var factory = Factory(); using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true); var viewer = User(); var other = User(); var name = Token() + "Café";
        db.Users.AddRange(viewer, other); var tag = Tag(name); var another = Tag(Token()); db.Hashtags.AddRange(tag, another);
        var when = new DateTime(2026, 11, 20, 9, 0, 0, DateTimeKind.Utc).AddTicks(2345678);
        var posts = Enumerable.Range(0, 4).Select(_ => Post(viewer.Id, "Tagged content", when)).ToArray(); db.Posts.AddRange(posts); foreach (var post in posts) Link(db, tag, post); await db.SaveChangesAsync();
        var first = await GetAsync(client, viewer.Id, TagPath(name, 1)); var cursor = Cursor(first); Assert.NotNull(cursor);
        await StatusAsync(client, viewer.Id, TagPath(another.Name, 1, cursor), HttpStatusCode.BadRequest);
        await StatusAsync(client, viewer.Id, TagPath(name, 2, cursor), HttpStatusCode.BadRequest);
        await StatusAsync(client, other.Id, TagPath(name, 1, cursor), HttpStatusCode.BadRequest);
        await StatusAsync(client, viewer.Id, SearchPath(name, "posts", 1, cursor), HttpStatusCode.BadRequest);
        var equivalent = name.Normalize(NormalizationForm.FormD).ToUpperInvariant();
        var second = await GetAsync(client, viewer.Id, TagPath(equivalent, 1, cursor));
        var expected = posts.OrderByDescending(post => new SqlGuid(post.Id)).Select(post => post.Id).ToArray();
        Assert.Equal(expected[0], Assert.Single(Items(first)).GetProperty("id").GetGuid());
        Assert.Equal(expected[1], Assert.Single(Items(second)).GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task Search_treats_sql_wildcards_as_literal_text_and_normalizes_compatibility_query_input()
    {
        await using var factory = Factory(); using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true); var viewer = User(); var token = Token(); db.Users.Add(viewer);
        var literal = token + "%_["; var matching = User(literal); var decoy = User(token + "anything"); db.Users.AddRange(matching, decoy);
        var matchingPost = Post(viewer.Id, literal + " caption"); var decoyPost = Post(viewer.Id, token + "anything caption"); var normalizedPost = Post(viewer.Id, token + " blue sky"); db.Posts.AddRange(matchingPost, decoyPost, normalizedPost); await db.SaveChangesAsync();
        Assert.Equal(matching.Id, Assert.Single(Items(await GetAsync(client, viewer.Id, SearchPath(literal, "users")), "users")).GetProperty("userId").GetGuid());
        Assert.Equal(matchingPost.Id, Assert.Single(Items(await GetAsync(client, viewer.Id, SearchPath(literal, "posts")), "posts")).GetProperty("id").GetGuid());
        var fullWidth = string.Concat(token.Select(character => (char)(character + 0xfee0)));
        var normalized = await GetAsync(client, viewer.Id, SearchPath("  #" + fullWidth + "\t blue   sky  ", "posts"));
        Assert.Equal(normalizedPost.Id, Assert.Single(Items(normalized, "posts")).GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task Maximum_query_and_hashtag_lengths_remain_searchable()
    {
        await using var factory = Factory(); using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true); var query = Token().PadRight(80, 'x'); var viewer = User(query);
        db.Users.Add(viewer); var post = Post(viewer.Id, query); db.Posts.Add(post);
        var tag = Tag(Token().PadRight(100, 'y')); db.Hashtags.Add(tag); Link(db, tag, post); await db.SaveChangesAsync();
        Assert.Equal(viewer.Id, Assert.Single(Items(await GetAsync(client, viewer.Id, SearchPath(query)), "users")).GetProperty("userId").GetGuid());
        Assert.Equal(post.Id, Assert.Single(Items(await GetAsync(client, viewer.Id, SearchPath(query, "posts")), "posts")).GetProperty("id").GetGuid());
        Assert.Equal(post.Id, Assert.Single(Items(await GetAsync(client, viewer.Id, TagPath(tag.Name)))).GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task Public_post_search_matches_hashtag_prefix_without_a_caption_match()
    {
        await using var factory = Factory(); using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true); var token = Token(); var viewer = User(); var privateAuthor = User();
        db.Users.AddRange(viewer, privateAuthor);
        db.UserSettings.Add(new UserSettings { UserId = privateAuthor.Id, IsPrivate = true });
        db.UserFollows.Add(new UserFollow { FollowerId = viewer.Id, FollowedId = privateAuthor.Id, CreatedAtUtc = DateTime.UtcNow });
        var matching = Post(viewer.Id, "A photo with an unrelated caption");
        var privateCopy = Post(privateAuthor.Id, "A private photo with an unrelated caption");
        var unrelated = Post(viewer.Id, "An entirely unrelated photo"); db.Posts.AddRange(matching, privateCopy, unrelated);
        var tag = Tag(token + "Journey"); var another = Tag(Token()); db.Hashtags.AddRange(tag, another);
        Link(db, tag, matching); Link(db, tag, privateCopy); Link(db, another, unrelated); await db.SaveChangesAsync();
        var found = await GetAsync(client, viewer.Id, SearchPath("#" + token, "posts"));
        Assert.Equal(matching.Id, Assert.Single(Items(found, "posts")).GetProperty("id").GetGuid());
        Assert.False(found.GetProperty("hasMore").GetBoolean());
    }

    [Fact]
    public async Task Post_search_is_bounded_and_uses_a_constant_number_of_sql_reads()
    {
        var capture = new CommandCapture(); await using var factory = Factory(capture); using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true); var viewer = User(); var token = Token(); db.Users.Add(viewer);
        db.Posts.AddRange(Enumerable.Range(0, 55).Select(index => Post(viewer.Id, token + " caption", DateTime.UtcNow.AddSeconds(-index)))); await db.SaveChangesAsync();
        capture.Commands.Clear(); var small = await GetAsync(client, viewer.Id, SearchPath(token, "posts", 1)); Assert.Single(Items(small, "posts")); var smallCount = capture.Commands.Count;
        capture.Commands.Clear(); var large = await GetAsync(client, viewer.Id, SearchPath(token, "posts", 50));
        Assert.Equal(50, Items(large, "posts").Length); Assert.True(large.GetProperty("hasMore").GetBoolean()); Assert.Equal(smallCount, capture.Commands.Count);
        Assert.InRange(capture.Commands.Count, 2, 6);
        var rootSql = Assert.Single(capture.Commands, command => command.Contains("FROM [Posts]", StringComparison.Ordinal));
        Assert.Contains("TOP(", rootSql); Assert.Contains("ORDER BY", rootSql); Assert.DoesNotContain("OFFSET", rootSql);
        Assert.Equal(20, Items(await GetAsync(client, viewer.Id, SearchPath(token, "posts")), "posts").Length);
    }

    private ApiTestFactory Factory(DbCommandInterceptor? capture = null) => new(fixture.Database(true).ConnectionString, commands: capture);
    private static string Token() => "search" + Guid.NewGuid().ToString("N")[..12];
    private static ApplicationUser User(string? displayName = null)
    {
        var user = EngagementApiTests.User(); if (displayName is not null) user.DisplayName = displayName; return user;
    }
    private static Post Post(Guid author, string caption, DateTime? when = null)
    {
        var post = EngagementApiTests.Post(author); post.Caption = caption; post.CreatedAtUtc = when ?? DateTime.UtcNow; post.UpdatedAtUtc = post.CreatedAtUtc; return post;
    }
    private static Hashtag Tag(string name, DateTime? when = null) => new() { Id = Guid.NewGuid(), Name = name.Normalize(NormalizationForm.FormKC), NormalizedName = name.Normalize(NormalizationForm.FormKC).ToUpperInvariant(), CreatedAtUtc = when ?? DateTime.UtcNow };
    private static UserBlock Block(Guid blocker, Guid blocked) => new() { BlockerId = blocker, BlockedId = blocked, CreatedAtUtc = DateTime.UtcNow };
    private static void Link(SocialWorldDbContext db, Hashtag tag, Post post) => db.PostHashtags.Add(new PostHashtag { PostId = post.Id, HashtagId = tag.Id });
    private static string SearchPath(string q, string? type = null, int? limit = null, string? cursor = null) => "/api/search?q=" + Uri.EscapeDataString(q) + (type is null ? "" : "&type=" + type) + (limit is null ? "" : "&limit=" + limit) + (cursor is null ? "" : "&cursor=" + Uri.EscapeDataString(cursor));
    private static string TagPath(string name, int? limit = null, string? cursor = null) => "/api/hashtags/" + Uri.EscapeDataString(name) + "/posts" + (limit is null ? "" : "?limit=" + limit) + (cursor is null ? "" : (limit is null ? "?" : "&") + "cursor=" + Uri.EscapeDataString(cursor));
    private static HttpRequestMessage Request(Guid? viewer, string path) => viewer is Guid user ? ApiTestFactory.AuthorizedRequest(HttpMethod.Get, path, ApiTestFactory.Token(subject: user.ToString())) : new HttpRequestMessage(HttpMethod.Get, path);
    private static JsonElement[] Items(JsonElement page, string property = "items") => page.GetProperty(property).EnumerateArray().ToArray();
    private static string? Cursor(JsonElement page) => page.GetProperty("nextCursor").GetString();
    private static async Task<JsonElement> GetAsync(HttpClient client, Guid viewer, string path)
    {
        using var request = Request(viewer, path); using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("no-store", response.Headers.CacheControl!.ToString());
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }
    private static async Task StatusAsync(HttpClient client, Guid? viewer, string path, HttpStatusCode expected)
    {
        using var request = Request(viewer, path); using var response = await client.SendAsync(request); Assert.Equal(expected, response.StatusCode);
    }
    private sealed class CommandCapture : DbCommandInterceptor
    {
        public ConcurrentQueue<string> Commands { get; } = new();
        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            Commands.Enqueue(command.CommandText); return ValueTask.FromResult(result);
        }
    }
}
