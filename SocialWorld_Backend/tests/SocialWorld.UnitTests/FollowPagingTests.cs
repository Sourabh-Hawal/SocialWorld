using SocialWorld.Api.Follows;
using Xunit;

namespace SocialWorld.UnitTests;

public sealed class FollowPagingTests
{
    [Fact]
    public void Cursor_round_trips_the_timestamp_and_id_as_utc()
    {
        var original = new FollowCursor(new DateTime(2026, 11, 12, 9, 30, 15, DateTimeKind.Utc).AddTicks(1234567), Guid.NewGuid());
        var encoded = original.Encode();

        Assert.DoesNotContain('+', encoded);
        Assert.DoesNotContain('/', encoded);
        Assert.DoesNotContain('=', encoded);
        Assert.True(FollowCursor.TryDecode(encoded, out var decoded));
        Assert.Equal(original, decoded);
        Assert.Equal(DateTimeKind.Utc, decoded.CreatedAtUtc.Kind);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("!!")]
    [InlineData("AAAA")]
    [InlineData("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA")]
    public void Malformed_cursors_are_rejected(string text)
    {
        Assert.False(FollowCursor.TryDecode(text, out _));
    }

    [Fact]
    public void Cursor_with_out_of_range_ticks_is_rejected()
    {
        var bytes = new byte[24];
        Array.Fill(bytes, (byte)0xFF, 0, 8);
        Assert.False(FollowCursor.TryDecode(System.Buffers.Text.Base64Url.EncodeToString(bytes), out _));
    }

    [Theory]
    [InlineData(null, 20)]
    [InlineData(1, 1)]
    [InlineData(50, 50)]
    public void Limits_inside_the_range_are_accepted(int? limit, int expected)
    {
        Assert.True(FollowPaging.TryRead(null, limit, out var cursor, out var take, out var errors));
        Assert.Null(cursor);
        Assert.Equal(expected, take);
        Assert.Empty(errors);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(51)]
    public void Limits_outside_the_range_are_rejected(int limit)
    {
        Assert.False(FollowPaging.TryRead(null, limit, out _, out _, out var errors));
        Assert.Contains("limit", errors.Keys);
    }

    [Fact]
    public void Page_trims_the_lookahead_row_and_points_at_the_last_returned_item()
    {
        var rows = Enumerable.Range(0, 3)
            .Select(index => new FollowCursor(DateTime.UnixEpoch.AddDays(-index), Guid.NewGuid()))
            .ToList();
        var page = FollowPaging.Page(rows, 2, row => row);

        Assert.True(page.HasMore);
        Assert.Equal(2, page.Items.Count);
        Assert.True(FollowCursor.TryDecode(page.NextCursor!, out var next));
        Assert.Equal(page.Items[^1], next);

        var last = FollowPaging.Page(rows.Take(1).ToList(), 2, row => row);
        Assert.False(last.HasMore);
        Assert.Null(last.NextCursor);
    }
}
