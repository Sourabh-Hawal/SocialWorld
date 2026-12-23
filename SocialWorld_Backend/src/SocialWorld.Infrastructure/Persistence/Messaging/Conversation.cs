using SocialWorld.Infrastructure.Identity;

namespace SocialWorld.Infrastructure.Persistence.Messaging;

/// <summary>Direct conversations are keyed by a stable pair hash; membership remains extensible for groups.</summary>
public sealed class Conversation
{
    public Guid Id { get; set; }
    public byte Kind { get; set; }
    public byte[]? DirectPairKey { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }

    public ICollection<ConversationMember> Members { get; set; } = new List<ConversationMember>();
    public ICollection<Message> Messages { get; set; } = new List<Message>();
}

public sealed class ConversationMember
{
    public Guid ConversationId { get; set; }
    public Guid UserId { get; set; }
    public DateTime JoinedAtUtc { get; set; }
    public DateTime? LeftAtUtc { get; set; }

    public Conversation Conversation { get; set; } = null!;
    public ApplicationUser User { get; set; } = null!;
}

public sealed class Message
{
    public Guid Id { get; set; }
    public Guid ConversationId { get; set; }
    public Guid SenderId { get; set; }
    public Guid ClientMessageId { get; set; }
    public string Body { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? DeletedAtUtc { get; set; }

    public Conversation Conversation { get; set; } = null!;
    public ApplicationUser Sender { get; set; } = null!;
    public ICollection<MessageReadReceipt> ReadReceipts { get; set; } = new List<MessageReadReceipt>();
    public ICollection<SocialWorld.Infrastructure.Persistence.Notifications.Notification> Notifications { get; set; } = new List<SocialWorld.Infrastructure.Persistence.Notifications.Notification>();
}

public sealed class MessageReadReceipt
{
    public Guid MessageId { get; set; }
    public Guid UserId { get; set; }
    public DateTime ReadAtUtc { get; set; }

    public Message Message { get; set; } = null!;
    public ApplicationUser User { get; set; } = null!;
}

public static class ConversationKinds
{
    public const byte Direct = 0;
}
