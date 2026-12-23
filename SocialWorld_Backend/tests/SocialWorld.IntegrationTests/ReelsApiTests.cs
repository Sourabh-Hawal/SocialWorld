using System.Buffers.Binary;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SocialWorld.Infrastructure.Persistence.Reels;
using Xunit;

namespace SocialWorld.IntegrationTests;

[Collection(SqlServerCollection.Name)]
public sealed class ReelsApiTests(SqlServerFixture fixture)
{
    [Fact]
    public async Task Reel_upload_view_and_range_delivery_are_protected_and_idempotent()
    {
        await using var factory = new ApiTestFactory(fixture.Database(true).ConnectionString);
        using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true);
        var owner = EngagementApiTests.User(); var viewer = EngagementApiTests.User();
        db.Users.AddRange(owner, viewer); await db.SaveChangesAsync();

        using var form = new MultipartFormDataContent();
        var content = new ByteArrayContent(Mp4(3)); content.Headers.ContentType = new MediaTypeHeaderValue("video/mp4");
        form.Add(content, "video", "clip.mp4"); form.Add(new StringContent("A short clip"), "caption");
        using var upload = ApiTestFactory.AuthorizedRequest(HttpMethod.Post, "/api/reels", ApiTestFactory.Token(subject: owner.Id.ToString())); upload.Content = form;
        using var createdResponse = await client.SendAsync(upload);
        var uploadBody = await createdResponse.Content.ReadAsStringAsync();
        Assert.True(createdResponse.StatusCode == HttpStatusCode.Created,
            $"Expected Created but was {(int)createdResponse.StatusCode}: {uploadBody}");
        var created = await createdResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("reel", created.GetProperty("kind").GetString());
        Assert.Equal(3, created.GetProperty("media")[0].GetProperty("durationSeconds").GetDecimal());
        var reelId = created.GetProperty("id").GetGuid(); var assetId = created.GetProperty("media")[0].GetProperty("assetId").GetGuid();

        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(client, viewer.Id, HttpMethod.Post, $"/api/reels/{reelId:D}/views")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(client, viewer.Id, HttpMethod.Post, $"/api/reels/{reelId:D}/views")).StatusCode);
        await using (var verify = fixture.CreateContext(true))
            Assert.Equal(1, await verify.ReelViews.CountAsync(item => item.PostId == reelId && item.ViewerId == viewer.Id));

        using var range = ApiTestFactory.AuthorizedRequest(HttpMethod.Get, $"/api/media/{assetId:D}", ApiTestFactory.Token(subject: viewer.Id.ToString()));
        range.Headers.Range = new RangeHeaderValue(0, 3);
        using var rangeResponse = await client.SendAsync(range);
        Assert.Equal(HttpStatusCode.PartialContent, rangeResponse.StatusCode);
        Assert.Equal(4, rangeResponse.Content.Headers.ContentLength);
    }

    private static async Task<HttpResponseMessage> SendAsync(HttpClient client, Guid caller, HttpMethod method, string path)
    {
        using var request = ApiTestFactory.AuthorizedRequest(method, path, ApiTestFactory.Token(subject: caller.ToString()));
        return await client.SendAsync(request);
    }

    private static byte[] Mp4(uint seconds)
    {
        var bytes = new byte[64]; BinaryPrimitives.WriteUInt32BigEndian(bytes, 24);
        "ftyp"u8.CopyTo(bytes.AsSpan(4)); "isom"u8.CopyTo(bytes.AsSpan(8)); "mvhd"u8.CopyTo(bytes.AsSpan(24));
        BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(40), 1); BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(44), seconds);
        return bytes;
    }
}
