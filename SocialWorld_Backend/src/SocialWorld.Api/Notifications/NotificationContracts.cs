namespace SocialWorld.Api.Notifications;

public sealed record NotificationActorView(
    Guid UserId,
    string Username,
    string DisplayName,
    string? AvatarUrl);

public sealed record NotificationView(
    Guid Id,
    string Kind,
    NotificationActorView? Actor,
    Guid? PostId,
    Guid? CommentId,
    bool IsRead,
    DateTime CreatedAtUtc,
    Guid? MessageId = null);

public sealed record UnreadCountView(int Count);
