using System.Data.Common;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using SocialWorld.Api.Posts;
using Xunit;

namespace SocialWorld.IntegrationTests;

[Collection(SqlServerCollection.Name)]
public sealed class PostProjectionRollbackTests(SqlServerFixture fixture)
{
    private static readonly byte[] Image = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==");

    [Fact]
    public async Task Failed_create_response_projection_rolls_back_the_post_media_and_new_hashtag()
    {
        var fault = new ProjectionFault();
        await using var factory = new ApiTestFactory(fixture.Database(true).ConnectionString, commands: fault);
        using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true);
        var owner = EngagementApiTests.User(); var marker = "createRollback" + Guid.NewGuid().ToString("N");
        db.Users.Add(owner); await db.SaveChangesAsync();

        fault.Arm();
        using var response = await CreateAsync(client, owner.Id, "An unsuccessful publication #" + marker);
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.True(fault.WasTriggered);
        Assert.False(await db.Posts.AnyAsync(post => post.UserId == owner.Id));
        Assert.False(await db.MediaAssets.AnyAsync(asset => asset.OwnerUserId == owner.Id));
        Assert.False(await db.PostMedia.AnyAsync(media => media.Post.UserId == owner.Id));
        Assert.False(await db.Hashtags.AnyAsync(tag => tag.NormalizedName == marker.ToUpperInvariant()));
        Assert.False(await db.PostHashtags.AnyAsync(link => link.Hashtag.NormalizedName == marker.ToUpperInvariant()));
    }

    [Fact]
    public async Task Failed_edit_response_projection_preserves_original_caption_tags_and_version()
    {
        var fault = new ProjectionFault();
        await using var factory = new ApiTestFactory(fixture.Database(true).ConnectionString, commands: fault);
        using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true);
        var owner = EngagementApiTests.User(); var marker = "editRollback" + Guid.NewGuid().ToString("N");
        var oldTag = marker + "original"; var newTag = marker + "replacement"; var originalCaption = "Original publication #" + oldTag;
        db.Users.Add(owner); await db.SaveChangesAsync();
        using var created = await CreateAsync(client, owner.Id, originalCaption);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var original = (await created.Content.ReadFromJsonAsync<PostView>())!;

        fault.Arm();
        using var request = ApiTestFactory.AuthorizedRequest(HttpMethod.Patch, $"/api/posts/{original.Id}", ApiTestFactory.Token(subject: owner.Id.ToString()));
        request.Headers.TryAddWithoutValidation("If-Match", $"\"{original.Version}\"");
        request.Content = JsonContent.Create(new UpdatePostRequest("Changed publication #" + newTag, null, [], []));
        using var edited = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.InternalServerError, edited.StatusCode);
        Assert.True(fault.WasTriggered);

        var stored = await db.Posts.AsNoTracking().SingleAsync(post => post.Id == original.Id);
        Assert.Equal(originalCaption, stored.Caption);
        Assert.Equal(original.Version, Convert.ToBase64String(stored.RowVersion));
        Assert.Equal(original.UpdatedAtUtc, stored.UpdatedAtUtc);
        Assert.Equal(oldTag.ToUpperInvariant(), Assert.Single(await db.PostHashtags
            .Where(link => link.PostId == original.Id).Select(link => link.Hashtag.NormalizedName).ToListAsync()));
        Assert.False(await db.Hashtags.AnyAsync(tag => tag.NormalizedName == newTag.ToUpperInvariant()));
        Assert.Equal(original.Media.Count, await db.PostMedia.CountAsync(media => media.PostId == original.Id));
    }

    private static async Task<HttpResponseMessage> CreateAsync(HttpClient client, Guid owner, string caption)
    {
        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(Image); file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(file, "images", "post.png"); form.Add(new StringContent(caption), "caption");
        using var request = ApiTestFactory.AuthorizedRequest(HttpMethod.Post, "/api/posts", ApiTestFactory.Token(subject: owner.ToString()));
        request.Content = form; return await client.SendAsync(request);
    }

    private sealed class ProjectionFault : DbCommandInterceptor
    {
        private int armed;
        public bool WasTriggered { get; private set; }
        public void Arm() => Interlocked.Exchange(ref armed, 1);

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command,
            CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            // Fail the response's SQL read after persistence work, without intercepting writes or
            // the independent verification context. This represents a projection/query failure.
            if (command.CommandText.Contains("FROM [Posts]", StringComparison.Ordinal)
                && command.CommandText.Contains("[PostLikes]", StringComparison.Ordinal)
                && Interlocked.CompareExchange(ref armed, 0, 1) == 1)
            {
                WasTriggered = true;
                throw new InvalidOperationException("Synthetic post response projection failure.");
            }
            return ValueTask.FromResult(result);
        }
    }
}
