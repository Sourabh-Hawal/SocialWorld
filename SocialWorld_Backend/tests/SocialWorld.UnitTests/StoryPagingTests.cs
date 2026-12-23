using Microsoft.AspNetCore.DataProtection;
using SocialWorld.Api.Follows;
using SocialWorld.Api.Stories;
using Xunit;

namespace SocialWorld.UnitTests;

public sealed class StoryPagingTests
{
    private readonly StoryPaging paging = new(new EphemeralDataProtectionProvider());
    private readonly Guid viewer = Guid.NewGuid();

    [Fact]
    public void Story_cursor_preserves_utc_precision_and_context()
    {
        var expected = new FollowCursor(new DateTime(2026, 11, 25, 10, 20, 30, DateTimeKind.Utc).AddTicks(1234567), Guid.NewGuid());
        var cursor = paging.Encode("stories", expected, viewer, 20);
        Assert.True(paging.TryRead(cursor, 20, "stories", viewer, out var position, out var take, out var errors));
        Assert.Equal(expected, position);
        Assert.Equal(DateTimeKind.Utc, position!.Value.CreatedAtUtc.Kind);
        Assert.Equal(20, take);
        Assert.Empty(errors);
    }

    [Fact]
    public void Story_cursor_rejects_account_limit_resource_and_purpose_reuse()
    {
        var cursor = paging.Encode("stories", new FollowCursor(DateTime.UtcNow, Guid.NewGuid()), viewer, 20);
        Assert.False(paging.TryRead(cursor, 20, "stories", Guid.NewGuid(), out _, out _, out _));
        Assert.False(paging.TryRead(cursor, 10, "stories", viewer, out _, out _, out _));
        Assert.False(paging.TryRead(cursor, 20, "viewers:00000000-0000-0000-0000-000000000001", viewer, out _, out _, out _));
        Assert.False(paging.TryRead(new FollowCursor(DateTime.UtcNow, Guid.NewGuid()).Encode(), 20, "stories", viewer, out _, out _, out _));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(51)]
    public void Story_cursor_rejects_out_of_range_limits(int limit)
    {
        Assert.False(paging.TryRead(null, limit, "stories", viewer, out _, out _, out var errors));
        Assert.Contains("limit", errors.Keys);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("invalid")]
    public void Story_cursor_rejects_invalid_values(string cursor)
    {
        Assert.False(paging.TryRead(cursor, 20, "stories", viewer, out _, out _, out var errors));
        Assert.Contains("cursor", errors.Keys);
    }
}
