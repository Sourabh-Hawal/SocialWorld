using SocialWorld.Api.Follows;
using SocialWorld.Infrastructure.Persistence.Notifications;
using Xunit;

namespace SocialWorld.UnitTests;

public sealed class NotificationRulesTests
{
    [Theory]
    [InlineData(NotificationKinds.Follow, "follow")]
    [InlineData(NotificationKinds.FollowRequest, "followRequest")]
    [InlineData(NotificationKinds.FollowApproved, "followApproved")]
    [InlineData(NotificationKinds.PostLike, "postLike")]
    [InlineData(NotificationKinds.Comment, "comment")]
    [InlineData(NotificationKinds.Reply, "reply")]
    [InlineData(NotificationKinds.PostTag, "postTag")]
    [InlineData(NotificationKinds.Message, "message")]
    public void Known_kinds_map_to_stable_names(byte kind, string name)
    {
        Assert.True(NotificationKinds.IsKnown(kind));
        Assert.Equal(name, NotificationKinds.Name(kind));
    }

    [Fact]
    public void Unknown_kinds_are_rejected()
    {
        Assert.False(NotificationKinds.IsKnown(0));
        Assert.False(NotificationKinds.IsKnown(9));
        Assert.Equal("unknown", NotificationKinds.Name(99));
    }

    [Fact]
    public void Follow_cursor_round_trips_for_notification_keysets()
    {
        var original = new FollowCursor(new DateTime(2026, 11, 23, 8, 0, 0, DateTimeKind.Utc), Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"));
        Assert.True(FollowCursor.TryDecode(original.Encode(), out var decoded));
        Assert.Equal(original.CreatedAtUtc, decoded.CreatedAtUtc);
        Assert.Equal(original.Id, decoded.Id);
    }
}
