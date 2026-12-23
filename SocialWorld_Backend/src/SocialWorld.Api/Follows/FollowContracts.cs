namespace SocialWorld.Api.Follows;

public static class FollowRelationship
{
    public const string Self = "self";
    public const string Following = "following";
    public const string Requested = "requested";
    public const string None = "none";
    public const string Blocked = "blocked";
}

public sealed record FollowStatusView(Guid UserId, string Status);

public sealed record FollowPage<T>(IReadOnlyList<T> Items, string? NextCursor, bool HasMore);

public sealed record FollowListItem(Guid UserId, string Username, string DisplayName, DateTime FollowedAtUtc);

public sealed record FollowRequestItem(
    Guid Id,
    Guid UserId,
    string Username,
    string DisplayName,
    DateTime RequestedAtUtc);
