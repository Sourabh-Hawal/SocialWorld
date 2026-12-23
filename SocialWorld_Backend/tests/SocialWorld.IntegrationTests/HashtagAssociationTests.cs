using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SocialWorld.Api.Posts;
using SocialWorld.Infrastructure.Identity;
using Xunit;

namespace SocialWorld.IntegrationTests;

[Collection(SqlServerCollection.Name)]
public sealed class HashtagAssociationTests(SqlServerFixture fixture)
{
    private static readonly byte[] Image = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==");

    [Fact]
    public async Task Create_and_edit_reconcile_caption_and_explicit_unicode_hashtags_without_duplicates()
    {
        await using var factory = Factory(); using var client = factory.CreateHttpsClient();
        var owner = await AddUserAsync();
        using var created = await CreateAsync(client, owner.Id, "Caption #cafe\u0301 #\uff33\uff4f\uff43\uff49\uff41\uff4c #\u0926\u0941\u0928\u093f\u092f\u093e", ["CAF\u00c9", "Social"]);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var post = (await created.Content.ReadFromJsonAsync<PostView>())!;
        Assert.Equal(3, post.Hashtags.Count);
        await using var db = fixture.CreateContext(true);
        var names = await db.PostHashtags.Where(link => link.PostId == post.Id).Select(link => link.Hashtag.NormalizedName).ToListAsync();
        Assert.Equal(new[] { "CAF\u00c9", "SOCIAL", "\u0926\u0941\u0928\u093f\u092f\u093e" }.Order(), names.Order());

        using var edit = await EditAsync(client, owner.Id, post.Id, post.Version!, "Replaced with #\u6771\u4eac", ["#\uff34\uff4f\uff4b\uff59\uff4f"]);
        Assert.Equal(HttpStatusCode.OK, edit.StatusCode);
        var updated = (await edit.Content.ReadFromJsonAsync<PostView>())!;
        Assert.Equal(new[] { "TOKYO", "\u6771\u4eac" }.Order(),
            (await db.PostHashtags.Where(link => link.PostId == post.Id).Select(link => link.Hashtag.NormalizedName).ToListAsync()).Order());
        using var clear = await EditAsync(client, owner.Id, post.Id, updated.Version!, "No hashtags remain", []);
        Assert.Equal(HttpStatusCode.OK, clear.StatusCode);
        Assert.Empty(await db.PostHashtags.Where(link => link.PostId == post.Id).ToListAsync());
    }

    [Fact]
    public async Task Concurrent_edits_with_one_version_commit_only_the_winning_caption_and_associations()
    {
        await using var factory = Factory(); using var client = factory.CreateHttpsClient();
        var owner = await AddUserAsync(); var marker = "atomic" + Guid.NewGuid().ToString("N");
        using var created = await CreateAsync(client, owner.Id, "Original", [marker + "original"]);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var post = (await created.Content.ReadFromJsonAsync<PostView>())!;
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = Enumerable.Range(0, 4).Select(async index =>
        {
            await start.Task;
            using var response = await EditAsync(client, owner.Id, post.Id, post.Version!, "Winner " + index, [marker + index]);
            return (Index: index, response.StatusCode);
        }).ToArray();
        start.SetResult(); var results = await Task.WhenAll(calls);
        var winner = Assert.Single(results, result => result.StatusCode == HttpStatusCode.OK);
        Assert.Equal(3, results.Count(result => result.StatusCode == HttpStatusCode.PreconditionFailed));
        await using var db = fixture.CreateContext(true);
        var stored = await db.Posts.AsNoTracking().SingleAsync(row => row.Id == post.Id);
        Assert.Equal("Winner " + winner.Index, stored.Caption);
        var tag = Assert.Single(await db.PostHashtags.Where(link => link.PostId == post.Id).Select(link => link.Hashtag.NormalizedName).ToListAsync());
        Assert.Equal((marker + winner.Index).ToUpperInvariant(), tag);
        Assert.Equal(2, await db.Hashtags.CountAsync(row => row.NormalizedName.StartsWith(marker.ToUpperInvariant())));

        // An explicit stale retry must also leave both fields and associations unchanged.
        using var stale = await EditAsync(client, owner.Id, post.Id, post.Version!, "Stale retry", [marker + "stale"]);
        Assert.Equal(HttpStatusCode.PreconditionFailed, stale.StatusCode);
        Assert.False(await db.Hashtags.AnyAsync(row => row.NormalizedName == (marker + "stale").ToUpperInvariant()));
        Assert.Equal(tag, Assert.Single(await db.PostHashtags.Where(link => link.PostId == post.Id).Select(link => link.Hashtag.NormalizedName).ToListAsync()));
    }

    [Fact]
    public async Task Parallel_creates_share_canonical_unicode_tags_even_when_input_orders_differ()
    {
        await using var factory = Factory(); using var client = factory.CreateHttpsClient();
        var owner = await AddUserAsync(); var marker = "parallel" + Guid.NewGuid().ToString("N");
        var first = marker + "caf\u00e9"; var equivalent = marker.ToUpperInvariant() + "CAFE\u0301";
        var second = marker + "other";
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = Enumerable.Range(0, 6).Select(async index =>
        {
            await start.Task;
            using var response = await CreateAsync(client, owner.Id, "Parallel post", index % 2 == 0 ? [first, second] : [second, equivalent]);
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            return (await response.Content.ReadFromJsonAsync<PostView>())!.Id;
        }).ToArray();
        start.SetResult(); var ids = await Task.WhenAll(calls);
        await using var db = fixture.CreateContext(true);
        Assert.Equal(2, await db.Hashtags.CountAsync(tag => tag.NormalizedName.StartsWith(marker.ToUpperInvariant())));
        Assert.Equal(12, await db.PostHashtags.CountAsync(link => ids.Contains(link.PostId)));
        var canonical = await db.Hashtags.SingleAsync(tag => tag.NormalizedName == first.ToUpperInvariant());
        Assert.Equal(6, await db.PostHashtags.CountAsync(link => link.HashtagId == canonical.Id));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Normalized_key_uses_binary_ordinal_collation_on_both_schema_installation_paths(bool viaEf)
    {
        await using var connection = await fixture.OpenAsync(viaEf);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT collation_name FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Hashtags') AND name = N'NormalizedName';";
        Assert.Equal("Latin1_General_100_BIN2", await command.ExecuteScalarAsync());
        command.CommandText = "SELECT CASE WHEN N'CAFÉ' COLLATE Latin1_General_100_BIN2 = N'CAFE' COLLATE Latin1_General_100_BIN2 THEN 1 ELSE 0 END;";
        Assert.Equal(0, Convert.ToInt32(await command.ExecuteScalarAsync()));
        command.CommandText = """
            SELECT i.filter_definition, c.name, ic.is_descending_key
            FROM sys.indexes i
            JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
            JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
            WHERE i.object_id = OBJECT_ID(N'dbo.Posts') AND i.name = N'IX_Posts_Discovery_CreatedAtUtc_Id'
              AND ic.key_ordinal > 0
            ORDER BY ic.key_ordinal;
            """;
        await using var rows = await command.ExecuteReaderAsync();
        foreach (var column in new[] { "CreatedAtUtc", "Id" })
        {
            Assert.True(await rows.ReadAsync());
            var filter = rows.GetString(0);
            Assert.Contains("[DeletedAtUtc] IS NULL", filter);
            Assert.Contains("[ArchivedAtUtc] IS NULL", filter);
            Assert.Equal(column, rows.GetString(1));
            Assert.True(rows.GetBoolean(2));
        }
        Assert.False(await rows.ReadAsync());
    }

    [Fact]
    public async Task Combined_caption_and_explicit_limit_rejects_the_entire_edit()
    {
        await using var factory = Factory(); using var client = factory.CreateHttpsClient();
        var owner = await AddUserAsync();
        using var created = await CreateAsync(client, owner.Id, "Original", ["preserved"]);
        var post = (await created.Content.ReadFromJsonAsync<PostView>())!;
        using var response = await EditAsync(client, owner.Id, post.Id, post.Version!, "One extra #captionTag",
            Enumerable.Range(0, 30).Select(index => "tag" + index).ToArray());
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await using var db = fixture.CreateContext(true);
        Assert.Equal("Original", (await db.Posts.AsNoTracking().SingleAsync(row => row.Id == post.Id)).Caption);
        Assert.Equal("PRESERVED", Assert.Single(await db.PostHashtags.Where(link => link.PostId == post.Id).Select(link => link.Hashtag.NormalizedName).ToListAsync()));
    }

    private ApiTestFactory Factory() => new(fixture.Database(true).ConnectionString);

    private async Task<ApplicationUser> AddUserAsync()
    {
        var name = "tag_" + Guid.NewGuid().ToString("N")[..20];
        var user = new ApplicationUser { Id = Guid.NewGuid(), UserName = name, NormalizedUserName = name.ToUpperInvariant(),
            DisplayName = "Hashtag User", Email = name + "@example.test", NormalizedEmail = (name + "@example.test").ToUpperInvariant(),
            EmailConfirmed = true, SecurityStamp = Guid.NewGuid().ToString(), CreatedAtUtc = DateTime.UtcNow };
        await using var db = fixture.CreateContext(true); db.Users.Add(user); await db.SaveChangesAsync(); return user;
    }

    private static async Task<HttpResponseMessage> CreateAsync(HttpClient client, Guid userId, string caption, IReadOnlyList<string> hashtags)
    {
        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(Image); file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(file, "images", "post.png"); form.Add(new StringContent(caption), "caption");
        form.Add(new StringContent(JsonSerializer.Serialize(hashtags)), "hashtags");
        using var request = ApiTestFactory.AuthorizedRequest(HttpMethod.Post, "/api/posts", ApiTestFactory.Token(subject: userId.ToString()));
        request.Content = form; return await client.SendAsync(request);
    }

    private static async Task<HttpResponseMessage> EditAsync(HttpClient client, Guid userId, Guid postId, string version, string caption, IReadOnlyList<string> hashtags)
    {
        using var request = ApiTestFactory.AuthorizedRequest(HttpMethod.Patch, $"/api/posts/{postId}", ApiTestFactory.Token(subject: userId.ToString()));
        request.Headers.TryAddWithoutValidation("If-Match", $"\"{version}\"");
        request.Content = JsonContent.Create(new UpdatePostRequest(caption, null, hashtags, []));
        return await client.SendAsync(request);
    }
}
