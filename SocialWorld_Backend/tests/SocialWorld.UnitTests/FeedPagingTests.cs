using Microsoft.AspNetCore.DataProtection;
using SocialWorld.Api.Feed;
using SocialWorld.Api.Follows;
using Xunit;

namespace SocialWorld.UnitTests;

public sealed class FeedPagingTests
{
    private readonly FeedPaging paging = new(new EphemeralDataProtectionProvider());
    private readonly Guid viewer = Guid.NewGuid();

    [Fact]
    public void Cursor_preserves_utc_tick_precision_and_guid()
    {
        var expected = new FeedPosition(new DateTime(2026, 11, 19, 10, 20, 30, DateTimeKind.Utc).AddTicks(1234567), Guid.NewGuid());
        var cursor = paging.Encode(expected, viewer, 20);
        Assert.True(paging.TryRead(cursor, null, viewer, out var position, out var take, out var errors));
        Assert.Equal(expected, position);
        Assert.Equal(DateTimeKind.Utc, position!.Value.CreatedAtUtc.Kind);
        Assert.Equal(20, take);
        Assert.Empty(errors);
        Assert.DoesNotContain('=', cursor);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(20)]
    [InlineData(50)]
    public void Boundary_limits_round_trip(int limit)
    {
        var cursor = paging.Encode(new FeedPosition(DateTime.UtcNow, Guid.NewGuid()), viewer, limit);
        Assert.True(paging.TryRead(cursor, limit, viewer, out _, out var take, out _));
        Assert.Equal(limit, take);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(51)]
    public void Out_of_range_limits_are_field_errors(int limit)
    {
        Assert.False(paging.TryRead(null, limit, viewer, out _, out _, out var errors));
        Assert.Contains("limit", errors.Keys);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("!!")]
    [InlineData("AAAA")]
    public void Invalid_encoding_is_a_field_error(string text)
    {
        Assert.False(paging.TryRead(text, 20, viewer, out _, out _, out var errors));
        Assert.Contains("cursor", errors.Keys);
    }

    [Fact]
    public void Cursors_reject_tampering_cross_account_limit_and_wrong_purpose()
    {
        var cursor = paging.Encode(new FeedPosition(DateTime.UtcNow, Guid.NewGuid()), viewer, 20);
        var bytes = System.Buffers.Text.Base64Url.DecodeFromChars(cursor);
        bytes[^1] ^= 1;
        Assert.False(paging.TryRead(System.Buffers.Text.Base64Url.EncodeToString(bytes), 20, viewer, out _, out _, out _));
        Assert.False(paging.TryRead(cursor, 20, Guid.NewGuid(), out _, out _, out _));
        Assert.False(paging.TryRead(cursor, 10, viewer, out _, out _, out _));
        Assert.False(paging.TryRead(new FollowCursor(DateTime.UtcNow, Guid.NewGuid()).Encode(), 20, viewer, out _, out _, out _));
        Assert.False(paging.TryRead(new string('A', 513), 20, viewer, out _, out _, out _));
    }
}
