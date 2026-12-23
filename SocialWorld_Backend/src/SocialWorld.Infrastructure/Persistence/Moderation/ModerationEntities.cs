using SocialWorld.Infrastructure.Identity;
using SocialWorld.Infrastructure.Persistence.Engagement;
using SocialWorld.Infrastructure.Persistence.Posts;

namespace SocialWorld.Infrastructure.Persistence.Moderation;

public static class ReportTargetType
{
    public const byte User = 1;
    public const byte Post = 2;
    public const byte Comment = 3;
}

public static class ReportStatus
{
    public const byte Pending = 0;
    public const byte Resolved = 1;
    public const byte Dismissed = 2;
}

public static class ModerationActionType
{
    public const byte Dismiss = 1;
    public const byte RemoveContent = 2;
}

public sealed class Report
{
    public Guid Id { get; set; }
    public Guid ReporterId { get; set; }
    public byte TargetType { get; set; }
    public Guid? TargetUserId { get; set; }
    public Guid? TargetPostId { get; set; }
    public Guid? TargetCommentId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? Description { get; set; }
    public byte Status { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? ResolvedAtUtc { get; set; }
    public byte[] RowVersion { get; set; } = [];

    public ApplicationUser Reporter { get; set; } = null!;
    public ApplicationUser? TargetUser { get; set; }
    public Post? TargetPost { get; set; }
    public Comment? TargetComment { get; set; }
    public ICollection<ModerationAction> Actions { get; set; } = new List<ModerationAction>();
}

public sealed class ModerationAction
{
    public Guid Id { get; set; }
    public Guid ReportId { get; set; }
    public Guid ModeratorId { get; set; }
    public byte ActionType { get; set; }
    public string? Note { get; set; }
    public DateTime CreatedAtUtc { get; set; }

    public Report Report { get; set; } = null!;
    public ApplicationUser Moderator { get; set; } = null!;
}

public sealed class AuditLog
{
    public Guid Id { get; set; }
    public Guid? ActorId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public Guid? TargetId { get; set; }
    public string? TraceId { get; set; }
    public DateTime CreatedAtUtc { get; set; }

    public ApplicationUser? Actor { get; set; }
}
