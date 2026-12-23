using Microsoft.AspNetCore.DataProtection;
using SocialWorld.Api.Admin;
using SocialWorld.Api.Follows;
using Xunit;

namespace SocialWorld.UnitTests;

public sealed class AdminPagingTests
{
    [Fact]
    public void Cursor_round_trips_for_same_admin_query_and_limit()
    {
        var paging = new AdminPaging(new EphemeralDataProtectionProvider());
        var admin = Guid.NewGuid();
        var position = new FollowCursor(new DateTime(2026, 12, 3, 10, 15, 0, DateTimeKind.Utc), Guid.NewGuid());
        var encoded = paging.Encode(position, admin, "alice", 20);
        Assert.True(paging.TryRead(encoded, 20, admin, "alice", out var decoded, out var take, out var errors));
        Assert.Equal(position, decoded);
        Assert.Equal(20, take);
        Assert.Empty(errors);
    }

    [Fact]
    public void Cursor_is_bound_to_admin_query_and_limit()
    {
        var paging = new AdminPaging(new EphemeralDataProtectionProvider());
        var admin = Guid.NewGuid();
        var encoded = paging.Encode(new FollowCursor(DateTime.UtcNow, Guid.NewGuid()), admin, "alice", 20);
        Assert.False(paging.TryRead(encoded, 20, Guid.NewGuid(), "alice", out _, out _, out _));
        Assert.False(paging.TryRead(encoded, 20, admin, "bob", out _, out _, out _));
        Assert.False(paging.TryRead(encoded, 10, admin, "alice", out _, out _, out _));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(51)]
    public void Limit_is_bounded(int limit)
    {
        var paging = new AdminPaging(new EphemeralDataProtectionProvider());
        Assert.False(paging.TryRead(null, limit, Guid.NewGuid(), string.Empty, out _, out _, out var errors));
        Assert.Contains("limit", errors.Keys);
    }
}
