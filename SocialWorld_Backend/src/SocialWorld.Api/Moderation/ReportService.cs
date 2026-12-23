using System.Data;
using Microsoft.EntityFrameworkCore;
using SocialWorld.Api.Posts;
using SocialWorld.Api.Engagement;
using SocialWorld.Api.Follows;
using SocialWorld.Api.Privacy;
using SocialWorld.Infrastructure.Persistence;
using SocialWorld.Infrastructure.Persistence.Engagement;
using SocialWorld.Infrastructure.Persistence.Moderation;

namespace SocialWorld.Api.Moderation;

public sealed class ReportService(SocialWorldDbContext db, ReportPaging paging, TimeProvider clock)
{
    public async Task<ReportCommandResult> CreateAsync(Guid reporterId, CreateReportRequest request, CancellationToken ct)
    {
        if (!await IsActiveAsync(reporterId, ct)) return new ReportCommandResult.Unavailable();
        var reason = request.Reason?.Trim() ?? string.Empty;
        var description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);
        if (reason.Length is < 1 or > 50) errors["reason"] = ["Reason must be between 1 and 50 characters."];
        if (description?.Length > 1000) errors["description"] = ["Description must be 1000 characters or fewer."];
        if (request.TargetId == Guid.Empty || request.TargetType is < ReportTargetType.User or > ReportTargetType.Comment)
            errors["target"] = ["Choose a valid report target."];
        if (errors.Count > 0) return new ReportCommandResult.Invalid(errors);
        if (!await CanReportTargetAsync(reporterId, request.TargetType, request.TargetId, ct)) return new ReportCommandResult.NotFound();

        var now = clock.GetUtcNow().UtcDateTime;
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var duplicate = await db.Reports.AnyAsync(item => item.ReporterId == reporterId && item.Status == ReportStatus.Pending
            && (request.TargetType == ReportTargetType.User && item.TargetUserId == request.TargetId
                || request.TargetType == ReportTargetType.Post && item.TargetPostId == request.TargetId
                || request.TargetType == ReportTargetType.Comment && item.TargetCommentId == request.TargetId), ct);
        if (duplicate) return new ReportCommandResult.Duplicate();
        var report = new Report
        {
            Id = Guid.NewGuid(), ReporterId = reporterId, TargetType = request.TargetType,
            TargetUserId = request.TargetType == ReportTargetType.User ? request.TargetId : null,
            TargetPostId = request.TargetType == ReportTargetType.Post ? request.TargetId : null,
            TargetCommentId = request.TargetType == ReportTargetType.Comment ? request.TargetId : null,
            Reason = reason, Description = description, Status = ReportStatus.Pending, CreatedAtUtc = now
        };
        db.Reports.Add(report);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return new ReportCommandResult.Created(new ReportReceipt(report.Id, report.TargetType, request.TargetId, report.Status, report.CreatedAtUtc));
    }

    public async Task<ReportPage?> ListAsync(Guid moderatorId, byte? status, FollowCursor? cursor, int take, CancellationToken ct)
    {
        if (!await IsActiveAsync(moderatorId, ct)) return null;
        var query = db.Reports.AsNoTracking().Where(item => status == null || item.Status == status.Value);
        if (cursor is { } position)
            query = query.Where(item => item.CreatedAtUtc < position.CreatedAtUtc
                || (item.CreatedAtUtc == position.CreatedAtUtc && item.Id.CompareTo(position.Id) < 0));
        var rows = await query.OrderByDescending(item => item.CreatedAtUtc).ThenByDescending(item => item.Id)
            .Take(take + 1).Select(item => new ReportView(item.Id, item.ReporterId, item.Reporter.UserName!, item.TargetType,
                item.TargetUserId ?? item.TargetPostId ?? item.TargetCommentId!.Value, item.Reason, item.Description,
                item.Status, item.CreatedAtUtc, item.ResolvedAtUtc, item.Actions.Count, Convert.ToBase64String(item.RowVersion))).ToListAsync(ct);
        var more = rows.Count > take;
        if (more) rows.RemoveAt(rows.Count - 1);
        var next = more && rows.Count > 0 ? paging.Encode(new FollowCursor(rows[^1].CreatedAtUtc, rows[^1].Id), moderatorId, take, status) : null;
        return new ReportPage(rows, next, more);
    }

    public async Task<ReportCommandResult> ActAsync(Guid moderatorId, Guid reportId, ModerationActionRequest request, byte[] version, string? traceId, CancellationToken ct)
    {
        if (!await IsActiveAsync(moderatorId, ct)) return new ReportCommandResult.Unavailable();
        if (request.ActionType is not (ModerationActionType.Dismiss or ModerationActionType.RemoveContent))
            return new ReportCommandResult.Invalid(new Dictionary<string, string[]> { ["actionType"] = ["Choose dismiss or remove content."] });
        if (request.Note?.Length > 1000) return new ReportCommandResult.Invalid(new Dictionary<string, string[]> { ["note"] = ["Note must be 1000 characters or fewer."] });

        var now = clock.GetUtcNow().UtcDateTime;
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var report = await db.Reports.FromSqlInterpolated($"""
            SELECT * FROM dbo.Reports WITH (UPDLOCK,HOLDLOCK) WHERE Id = {reportId}
            """).SingleOrDefaultAsync(ct);
        if (report is null) return new ReportCommandResult.NotFound();
        if (report.Status != ReportStatus.Pending) return new ReportCommandResult.Conflict();
        if (version.Length != report.RowVersion.Length || !System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(version, report.RowVersion))
            return new ReportCommandResult.Stale();
        if (request.ActionType == ModerationActionType.RemoveContent)
        {
            if (report.TargetType == ReportTargetType.Post)
            {
                var post = await db.Posts.SingleOrDefaultAsync(item => item.Id == report.TargetPostId, ct);
                if (post is not null) { post.DeletedAtUtc ??= now; post.UpdatedAtUtc = now; }
            }
            else if (report.TargetType == ReportTargetType.Comment)
            {
                var comment = await db.Comments.SingleOrDefaultAsync(item => item.Id == report.TargetCommentId, ct);
                if (comment is not null) { comment.DeletedAtUtc ??= now; comment.UpdatedAtUtc = now; comment.Body = string.Empty; }
            }
            else return new ReportCommandResult.Invalid(new Dictionary<string, string[]> { ["actionType"] = ["User reports can only be dismissed in this phase."] });
        }
        report.Status = request.ActionType == ModerationActionType.Dismiss ? ReportStatus.Dismissed : ReportStatus.Resolved;
        report.ResolvedAtUtc = now;
        var action = new ModerationAction { Id = Guid.NewGuid(), ReportId = report.Id, ModeratorId = moderatorId,
            ActionType = request.ActionType, Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim(), CreatedAtUtc = now };
        db.ModerationActions.Add(action);
        db.AuditLogs.Add(new AuditLog { Id = Guid.NewGuid(), ActorId = moderatorId,
            EventType = request.ActionType == ModerationActionType.Dismiss ? "ReportDismissed" : "ReportedContentRemoved",
            TargetId = report.Id, TraceId = traceId, CreatedAtUtc = now });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return new ReportCommandResult.Actioned(new ModerationActionView(action.Id, report.Id, moderatorId, action.ActionType,
            action.Note, action.CreatedAtUtc, report.Status, Convert.ToBase64String(report.RowVersion)));
    }

    private async Task<bool> CanReportTargetAsync(Guid reporterId, byte targetType, Guid targetId, CancellationToken ct)
    {
        if (targetType == ReportTargetType.User)
            return targetId != reporterId && await db.Users.AnyAsync(user => user.Id == targetId && !user.IsSuspended && user.UserName != null
                && !db.UserBlocks.Between(reporterId, targetId).Any(), ct);
        if (targetType == ReportTargetType.Post)
        {
            var post = await db.Posts.AsNoTracking().SingleOrDefaultAsync(item => item.Id == targetId, ct);
            return post is not null && await db.CanViewPostAsync(post, reporterId, ct);
        }
        var comment = await db.Comments.AsNoTracking().SingleOrDefaultAsync(item => item.Id == targetId, ct);
        return comment is not null && await db.VisibleComments(reporterId).AnyAsync(item => item.Id == comment.Id, ct);
    }

    private Task<bool> IsActiveAsync(Guid id, CancellationToken ct) => db.Users.AnyAsync(user => user.Id == id && !user.IsSuspended && user.UserName != null, ct);
}
