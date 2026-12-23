using System.Data;
using Microsoft.EntityFrameworkCore;
using SocialWorld.Api.Follows;
using SocialWorld.Domain.Accounts;
using SocialWorld.Infrastructure.Identity;
using SocialWorld.Infrastructure.Persistence;
using SocialWorld.Infrastructure.Persistence.Moderation;

namespace SocialWorld.Api.Admin;

public sealed class AdminService(
    SocialWorldDbContext db,
    AdminPaging paging,
    TimeProvider clock)
{
    public async Task<AdminStatisticsDto?> StatisticsAsync(Guid adminId, CancellationToken ct)
    {
        if (!await IsActiveAdminAsync(adminId, ct)) return null;
        var totalUsers = await db.Users.CountAsync(ct);
        var suspendedUsers = await db.Users.CountAsync(user => user.IsSuspended, ct);
        return new AdminStatisticsDto(
            totalUsers,
            totalUsers - suspendedUsers,
            suspendedUsers,
            await db.Posts.CountAsync(ct),
            await db.Reports.CountAsync(ct),
            await db.Reports.CountAsync(report => report.Status == ReportStatus.Pending, ct));
    }

    public async Task<AdminUserPage?> UsersAsync(Guid adminId, string? text, FollowCursor? cursor, int take, CancellationToken ct)
    {
        if (!await IsActiveAdminAsync(adminId, ct)) return null;
        var queryText = (text ?? string.Empty).Trim();
        if (queryText.Length > 80) return null;
        var query = db.Users.AsNoTracking();
        if (queryText.Length > 0)
        {
            var pattern = $"%{EscapeLikeLiteral(queryText)}%";
            query = query.Where(user =>
                EF.Functions.Like(user.UserName!, pattern, "\\")
                || EF.Functions.Like(user.DisplayName, pattern, "\\")
                || EF.Functions.Like(user.Email!, pattern, "\\"));
        }
        if (cursor is { } position)
            query = query.Where(user => user.CreatedAtUtc < position.CreatedAtUtc
                || user.CreatedAtUtc == position.CreatedAtUtc && user.Id.CompareTo(position.Id) < 0);
        var rows = await query.OrderByDescending(user => user.CreatedAtUtc).ThenByDescending(user => user.Id)
            .Take(take + 1)
            .Select(user => new AdminUserRow(user.Id, user.UserName!, user.DisplayName, user.Email!, user.CreatedAtUtc, user.IsSuspended))
            .ToListAsync(ct);
        var more = rows.Count > take;
        if (more) rows.RemoveAt(rows.Count - 1);
        if (rows.Count == 0) return new AdminUserPage([], null, more);
        var ids = rows.Select(row => row.Id).ToArray();
        var roleRows = await (
            from membership in db.UserRoles
            join role in db.Roles on membership.RoleId equals role.Id
            where ids.Contains(membership.UserId)
            select new { membership.UserId, Role = role.Name! })
            .ToListAsync(ct);
        var roles = roleRows.GroupBy(row => row.UserId).ToDictionary(group => group.Key,
            group => (IReadOnlyList<string>)group.Select(row => row.Role).OrderBy(value => value, StringComparer.Ordinal).ToArray());
        var items = rows.Select(row => new AdminUserView(row.Id, row.Username, row.DisplayName, row.Email,
            row.CreatedAtUtc, row.IsSuspended, roles.TryGetValue(row.Id, out var values) ? values : Array.Empty<string>())).ToArray();
        var next = more ? paging.Encode(new FollowCursor(rows[^1].CreatedAtUtc, rows[^1].Id), adminId, queryText, take) : null;
        return new AdminUserPage(items, next, more);
    }

    public Task<AdminCommandResult> SuspendAsync(Guid adminId, Guid targetId, SuspendUserRequest request, string? traceId, CancellationToken ct)
        => ChangeSuspensionAsync(adminId, targetId, request.Reason, true, traceId, ct);

    public Task<AdminCommandResult> ReactivateAsync(Guid adminId, Guid targetId, string? traceId, CancellationToken ct)
        => ChangeSuspensionAsync(adminId, targetId, null, false, traceId, ct);

    private async Task<AdminCommandResult> ChangeSuspensionAsync(Guid adminId, Guid targetId, string? reason, bool suspend, string? traceId, CancellationToken ct)
    {
        if (!await IsActiveAdminAsync(adminId, ct)) return new AdminCommandResult.Unavailable();
        if (targetId == Guid.Empty)
            return new AdminCommandResult.Conflict("InvalidTarget", "A valid account is required.");
        if (suspend)
        {
            reason = reason?.Trim();
            if (string.IsNullOrWhiteSpace(reason) || reason.Length > 500)
                return new AdminCommandResult.Invalid(new Dictionary<string, string[]> { ["reason"] = ["Reason must be between 1 and 500 characters."] });
        }

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var target = await db.Users.FromSqlInterpolated($"SELECT * FROM dbo.AspNetUsers WITH (UPDLOCK,HOLDLOCK) WHERE Id = {targetId}")
            .SingleOrDefaultAsync(ct);
        if (target is null) return new AdminCommandResult.NotFound();
        if (suspend && targetId == adminId)
        {
            var code = await ActiveAdminCountAsync(ct) <= 1 ? "LastAdmin" : "SelfProtection";
            var detail = code == "LastAdmin"
                ? "The last active administrator cannot be suspended."
                : "An administrator cannot suspend their own account.";
            return new AdminCommandResult.Conflict(code, detail);
        }
        if (target.IsSuspended == suspend)
        {
            await transaction.CommitAsync(ct);
            return new AdminCommandResult.Succeeded();
        }

        if (suspend && await IsAdminAsync(target.Id, ct))
        {
            var activeAdmins = await ActiveAdminCountAsync(ct);
            if (activeAdmins <= 1)
                return new AdminCommandResult.Conflict("LastAdmin", "The last active administrator cannot be suspended.");
        }

        var now = clock.GetUtcNow().UtcDateTime;
        target.IsSuspended = suspend;
        if (suspend)
            await RevokeSessionsAsync(target.Id, now, ct);
        db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(), ActorId = adminId,
            EventType = suspend ? "AdminUserSuspended" : "AdminUserReactivated",
            TargetId = target.Id, TraceId = traceId, CreatedAtUtc = now
        });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return new AdminCommandResult.Succeeded();
    }

    private async Task RevokeSessionsAsync(Guid userId, DateTime now, CancellationToken ct)
    {
        var sessions = await db.AuthSessions.Where(session => session.UserId == userId && session.RevokedAtUtc == null).ToListAsync(ct);
        foreach (var session in sessions) session.RevokedAtUtc = now;
        if (sessions.Count == 0) return;
        var ids = sessions.Select(session => session.Id).ToArray();
        var tokens = await db.RefreshTokens.Where(token => ids.Contains(token.SessionId) && token.RevokedAtUtc == null).ToListAsync(ct);
        foreach (var token in tokens) token.RevokedAtUtc = now;
    }

    private async Task<bool> IsActiveAdminAsync(Guid id, CancellationToken ct) =>
        await db.Users.AnyAsync(user => user.Id == id && !user.IsSuspended && user.UserName != null, ct)
        && await IsAdminAsync(id, ct);

    private async Task<bool> IsAdminAsync(Guid id, CancellationToken ct) =>
        await (from membership in db.UserRoles
               join role in db.Roles on membership.RoleId equals role.Id
               where membership.UserId == id && role.Name == SystemRoles.Admin
               select membership.UserId).AnyAsync(ct);

    private Task<int> ActiveAdminCountAsync(CancellationToken ct) =>
        (from membership in db.UserRoles
         join role in db.Roles on membership.RoleId equals role.Id
         join user in db.Users on membership.UserId equals user.Id
         where role.Name == SystemRoles.Admin && !user.IsSuspended && user.UserName != null
         select membership.UserId).CountAsync(ct);

    private static string EscapeLikeLiteral(string value) => value
        .Replace("\\", "\\\\", StringComparison.Ordinal)
        .Replace("%", "\\%", StringComparison.Ordinal)
        .Replace("_", "\\_", StringComparison.Ordinal)
        .Replace("[", "\\[", StringComparison.Ordinal);

    private sealed record AdminUserRow(Guid Id, string Username, string DisplayName, string Email, DateTime CreatedAtUtc, bool IsSuspended);
}
