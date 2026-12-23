using System.ComponentModel.DataAnnotations;

namespace SocialWorld.Api.Moderation;

public sealed record CreateReportRequest(
    [Required] byte TargetType,
    [Required] Guid TargetId,
    [Required, StringLength(50, MinimumLength = 1)] string Reason,
    [StringLength(1000)] string? Description);

public sealed record ReportReceipt(Guid Id, byte TargetType, Guid TargetId, byte Status, DateTime CreatedAtUtc);

public sealed record ReportView(
    Guid Id,
    Guid ReporterId,
    string ReporterUsername,
    byte TargetType,
    Guid TargetId,
    string Reason,
    string? Description,
    byte Status,
    DateTime CreatedAtUtc,
    DateTime? ResolvedAtUtc,
    int ActionCount,
    string Version);

public sealed record ReportPage(IReadOnlyList<ReportView> Items, string? NextCursor, bool HasMore);

public sealed record ModerationActionRequest(
    [Required] byte ActionType,
    [StringLength(1000)] string? Note);

public sealed record ModerationActionView(
    Guid Id,
    Guid ReportId,
    Guid ModeratorId,
    byte ActionType,
    string? Note,
    DateTime CreatedAtUtc,
    byte ReportStatus,
    string ReportVersion);

public abstract record ReportCommandResult
{
    private ReportCommandResult() { }
    public sealed record Created(ReportReceipt Receipt) : ReportCommandResult;
    public sealed record Invalid(IReadOnlyDictionary<string, string[]> Errors) : ReportCommandResult;
    public sealed record NotFound : ReportCommandResult;
    public sealed record Duplicate : ReportCommandResult;
    public sealed record Unavailable : ReportCommandResult;
    public sealed record Conflict : ReportCommandResult;
    public sealed record Stale : ReportCommandResult;
    public sealed record Actioned(ModerationActionView Action) : ReportCommandResult;
}
