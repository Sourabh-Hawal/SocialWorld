using SocialWorld.Infrastructure.Identity;
using SocialWorld.Infrastructure.Persistence.Engagement;
using SocialWorld.Infrastructure.Persistence.Posts;
using SocialWorld.Infrastructure.Persistence.Messaging;

namespace SocialWorld.Infrastructure.Persistence.Notifications;

/// <summary>
/// Persistent recipient event. Message notifications are inserted in the same transaction as the message.
/// Kind values: Follow=1, FollowRequest=2, FollowApproved=3, PostLike=4, Comment=5, Reply=6, PostTag=7, Message=8.
/// </summary>
public sealed class Notification
{
    public Guid Id { get; set; }
    public Guid RecipientId { get; set; }
    public Guid? ActorId { get; set; }
    public byte Kind { get; set; }
    public Guid? PostId { get; set; }
    public Guid? CommentId { get; set; }
    public Guid? MessageId { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public ApplicationUser Recipient { get; set; } = null!;
    public ApplicationUser? Actor { get; set; }
    public Post? Post { get; set; }
    public Comment? Comment { get; set; }
    public Message? Message { get; set; }
}

public static class NotificationKinds
{
    public const byte Follow = 1;
    public const byte FollowRequest = 2;
    public const byte FollowApproved = 3;
    public const byte PostLike = 4;
    public const byte Comment = 5;
    public const byte Reply = 6;
    public const byte PostTag = 7;
    public const byte Message = 8;

    public static bool IsKnown(byte kind) => kind is >= Follow and <= Message;

    public static string Name(byte kind) => kind switch
    {
        Follow => "follow",
        FollowRequest => "followRequest",
        FollowApproved => "followApproved",
        PostLike => "postLike",
        Comment => "comment",
        Reply => "reply",
        PostTag => "postTag",
        Message => "message",
        _ => "unknown"
    };
}
