using Microsoft.EntityFrameworkCore;
using SocialWorld.Api.Notifications;
using SocialWorld.Api.Privacy;
using SocialWorld.Infrastructure.Persistence;
using SocialWorld.Infrastructure.Persistence.Notifications;

namespace SocialWorld.Api.Follows;

public sealed class FollowService(SocialWorldDbContext db, TimeProvider clock, NotificationWriter notifications)
{
    public async Task<FollowCommandResult> FollowAsync(Guid callerId, Guid targetId, CancellationToken cancellationToken)
    {
        if (callerId == targetId)
            return new FollowCommandResult.Self();
        if (!await IsActiveAsync(callerId, cancellationToken))
            return new FollowCommandResult.Unavailable();
        if (!await IsActiveAsync(targetId, cancellationToken))
            return new FollowCommandResult.NotFound();
        if (await BlockedResultAsync(callerId, targetId, cancellationToken) is { } blocked)
            return blocked;
        if (await db.UserFollows.AnyAsync(
                follow => follow.FollowerId == callerId && follow.FollowedId == targetId, cancellationToken))
            return new FollowCommandResult.Status(FollowRelationship.Following);

        var now = clock.GetUtcNow().UtcDateTime;
        // Lock block pairs in GUID order so concurrent BlockAsync writers cannot reverse the lock sequence.
        var (blockLow, blockHigh) = callerId.CompareTo(targetId) < 0 ? (callerId, targetId) : (targetId, callerId);
        var isPrivate = await db.UserSettings.AnyAsync(
            settings => settings.UserId == targetId && settings.IsPrivate, cancellationToken);
        if (isPrivate)
        {
            if (await db.FollowRequests.AnyAsync(
                    request => request.RequesterId == callerId && request.TargetId == targetId, cancellationToken))
                return new FollowCommandResult.Status(FollowRelationship.Requested);

            try
            {
                var requestId = Guid.NewGuid();
                var inserted = await db.RetryOnDeadlockAsync(async () =>
                {
                    await using var transaction = await db.Database.BeginTransactionAsync(
                        System.Data.IsolationLevel.ReadCommitted, cancellationToken);
                    var count = await db.Database.ExecuteSqlInterpolatedAsync($"""
                        INSERT dbo.FollowRequests(Id, RequesterId, TargetId, CreatedAtUtc)
                        SELECT {requestId}, {callerId}, {targetId}, {now}
                        WHERE NOT EXISTS (
                                SELECT 1 FROM dbo.UserBlocks WITH (UPDLOCK, HOLDLOCK)
                                WHERE BlockerId = {blockLow} AND BlockedId = {blockHigh})
                          AND NOT EXISTS (
                                SELECT 1 FROM dbo.UserBlocks WITH (UPDLOCK, HOLDLOCK)
                                WHERE BlockerId = {blockHigh} AND BlockedId = {blockLow})
                          AND NOT EXISTS (
                                SELECT 1 FROM dbo.FollowRequests WITH (UPDLOCK, HOLDLOCK)
                                WHERE RequesterId = {callerId} AND TargetId = {targetId});
                        """, cancellationToken);
                    if (count > 0)
                        await notifications.AddAsync(targetId, callerId, NotificationKinds.FollowRequest, null, null, cancellationToken);
                    await transaction.CommitAsync(cancellationToken);
                    if (count > 0) await notifications.FlushAsync(cancellationToken);
                    return count;
                }, cancellationToken);
                if (inserted == 0 && await BlockedResultAsync(callerId, targetId, cancellationToken) is { } lost)
                    return lost;
                return new FollowCommandResult.Status(FollowRelationship.Requested);
            }
            catch (Exception exception) when (BlockQueries.IsDeadlock(exception))
            {
                return await ResolveAfterContentionAsync(callerId, targetId, cancellationToken);
            }
        }

        try
        {
            var followed = await db.RetryOnDeadlockAsync(async () =>
            {
                await using var transaction = await db.Database.BeginTransactionAsync(
                    System.Data.IsolationLevel.ReadCommitted, cancellationToken);
                var count = await db.Database.ExecuteSqlInterpolatedAsync($"""
                    INSERT dbo.UserFollows(FollowerId, FollowedId, CreatedAtUtc)
                    SELECT {callerId}, {targetId}, {now}
                    WHERE NOT EXISTS (
                            SELECT 1 FROM dbo.UserBlocks WITH (UPDLOCK, HOLDLOCK)
                            WHERE BlockerId = {blockLow} AND BlockedId = {blockHigh})
                      AND NOT EXISTS (
                            SELECT 1 FROM dbo.UserBlocks WITH (UPDLOCK, HOLDLOCK)
                            WHERE BlockerId = {blockHigh} AND BlockedId = {blockLow})
                      AND NOT EXISTS (
                            SELECT 1 FROM dbo.UserFollows WITH (UPDLOCK, HOLDLOCK)
                            WHERE FollowerId = {callerId} AND FollowedId = {targetId});
                    """, cancellationToken);
                await db.Database.ExecuteSqlInterpolatedAsync(
                    $"DELETE dbo.FollowRequests WHERE RequesterId = {callerId} AND TargetId = {targetId};",
                    cancellationToken);
                if (count > 0)
                    await notifications.AddAsync(targetId, callerId, NotificationKinds.Follow, null, null, cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                if (count > 0) await notifications.FlushAsync(cancellationToken);
                return count;
            }, cancellationToken);
            if (followed == 0 && await BlockedResultAsync(callerId, targetId, cancellationToken) is { } raced)
                return raced;
            return new FollowCommandResult.Status(FollowRelationship.Following);
        }
        catch (Exception exception) when (BlockQueries.IsDeadlock(exception))
        {
            return await ResolveAfterContentionAsync(callerId, targetId, cancellationToken);
        }
    }

    public async Task<FollowCommandResult> UnfollowAsync(Guid callerId, Guid targetId, CancellationToken cancellationToken)
    {
        if (callerId == targetId)
            return new FollowCommandResult.Self();
        if (!await db.Users.AnyAsync(user => user.Id == targetId, cancellationToken))
            return new FollowCommandResult.NotFound();

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.UserFollows
            .Where(follow => follow.FollowerId == callerId && follow.FollowedId == targetId)
            .ExecuteDeleteAsync(cancellationToken);
        await db.FollowRequests
            .Where(request => request.RequesterId == callerId && request.TargetId == targetId)
            .ExecuteDeleteAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new FollowCommandResult.Removed();
    }

    public async Task<FollowPage<FollowListItem>?> FollowersAsync(
        Guid targetId, Guid? callerId, FollowCursor? cursor, int take, CancellationToken cancellationToken)
    {
        if (!await CanSeeRelationshipsAsync(targetId, callerId, cancellationToken))
            return null;

        var query = db.UserFollows.AsNoTracking()
            .Where(follow => follow.FollowedId == targetId && !follow.Follower.IsSuspended);
        if (callerId is Guid viewer)
        {
            query = query.Where(follow => !db.UserBlocks.Any(block =>
                (block.BlockerId == viewer && block.BlockedId == follow.FollowerId)
                || (block.BlockerId == follow.FollowerId && block.BlockedId == viewer)));
        }

        if (cursor is { } position)
        {
            query = query.Where(follow => follow.CreatedAtUtc < position.CreatedAtUtc
                || (follow.CreatedAtUtc == position.CreatedAtUtc && follow.FollowerId.CompareTo(position.Id) < 0));
        }

        var rows = await query
            .OrderByDescending(follow => follow.CreatedAtUtc)
            .ThenByDescending(follow => follow.FollowerId)
            .Take(take + 1)
            .Select(follow => new FollowListItem(
                follow.FollowerId, follow.Follower.UserName!, follow.Follower.DisplayName, follow.CreatedAtUtc))
            .ToListAsync(cancellationToken);
        return FollowPaging.Page(rows, take, item => new FollowCursor(item.FollowedAtUtc, item.UserId));
    }

    public async Task<FollowPage<FollowListItem>?> FollowingAsync(
        Guid targetId, Guid? callerId, FollowCursor? cursor, int take, CancellationToken cancellationToken)
    {
        if (!await CanSeeRelationshipsAsync(targetId, callerId, cancellationToken))
            return null;

        var query = db.UserFollows.AsNoTracking()
            .Where(follow => follow.FollowerId == targetId && !follow.Followed.IsSuspended);
        if (callerId is Guid viewer)
        {
            query = query.Where(follow => !db.UserBlocks.Any(block =>
                (block.BlockerId == viewer && block.BlockedId == follow.FollowedId)
                || (block.BlockerId == follow.FollowedId && block.BlockedId == viewer)));
        }

        if (cursor is { } position)
        {
            query = query.Where(follow => follow.CreatedAtUtc < position.CreatedAtUtc
                || (follow.CreatedAtUtc == position.CreatedAtUtc && follow.FollowedId.CompareTo(position.Id) < 0));
        }

        var rows = await query
            .OrderByDescending(follow => follow.CreatedAtUtc)
            .ThenByDescending(follow => follow.FollowedId)
            .Take(take + 1)
            .Select(follow => new FollowListItem(
                follow.FollowedId, follow.Followed.UserName!, follow.Followed.DisplayName, follow.CreatedAtUtc))
            .ToListAsync(cancellationToken);
        return FollowPaging.Page(rows, take, item => new FollowCursor(item.FollowedAtUtc, item.UserId));
    }

    public async Task<FollowPage<FollowRequestItem>> IncomingRequestsAsync(
        Guid callerId, FollowCursor? cursor, int take, CancellationToken cancellationToken)
    {
        var query = db.FollowRequests.AsNoTracking()
            .Where(request => request.TargetId == callerId && !request.Requester.IsSuspended);
        if (cursor is { } position)
        {
            query = query.Where(request => request.CreatedAtUtc < position.CreatedAtUtc
                || (request.CreatedAtUtc == position.CreatedAtUtc && request.Id.CompareTo(position.Id) < 0));
        }

        var rows = await query
            .OrderByDescending(request => request.CreatedAtUtc)
            .ThenByDescending(request => request.Id)
            .Take(take + 1)
            .Select(request => new FollowRequestItem(
                request.Id,
                request.RequesterId,
                request.Requester.UserName!,
                request.Requester.DisplayName,
                request.CreatedAtUtc))
            .ToListAsync(cancellationToken);
        return FollowPaging.Page(rows, take, item => new FollowCursor(item.RequestedAtUtc, item.Id));
    }

    public async Task<FollowCommandResult> ApproveAsync(Guid callerId, Guid requestId, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.ReadCommitted, cancellationToken);
        var requesterId = await db.FollowRequests.AsNoTracking()
            .Where(request => request.Id == requestId
                && request.TargetId == callerId
                && !request.Requester.IsSuspended)
            .Select(request => (Guid?)request.RequesterId)
            .SingleOrDefaultAsync(cancellationToken);
        if (requesterId is not Guid follower)
            return new FollowCommandResult.NotFound();

        var claimed = await db.FollowRequests
            .Where(request => request.Id == requestId && request.TargetId == callerId)
            .ExecuteDeleteAsync(cancellationToken);
        if (claimed != 1)
        {
            await transaction.RollbackAsync(cancellationToken);
            return new FollowCommandResult.NotFound();
        }

        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT dbo.UserFollows(FollowerId, FollowedId)
            SELECT {follower}, {callerId}
            WHERE NOT EXISTS (
                    SELECT 1 FROM dbo.UserBlocks WITH (UPDLOCK, HOLDLOCK)
                    WHERE BlockerId = {follower} AND BlockedId = {callerId})
              AND NOT EXISTS (
                    SELECT 1 FROM dbo.UserBlocks WITH (UPDLOCK, HOLDLOCK)
                    WHERE BlockerId = {callerId} AND BlockedId = {follower})
              AND NOT EXISTS (
                    SELECT 1 FROM dbo.UserFollows WITH (UPDLOCK, HOLDLOCK)
                    WHERE FollowerId = {follower} AND FollowedId = {callerId});
            """, cancellationToken);
        await notifications.AddAsync(follower, callerId, NotificationKinds.FollowApproved, null, null, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        await notifications.FlushAsync(cancellationToken);
        return new FollowCommandResult.Removed();
    }

    public async Task<FollowCommandResult> DeclineAsync(Guid callerId, Guid requestId, CancellationToken cancellationToken)
    {
        var removed = await db.FollowRequests
            .Where(request => request.Id == requestId && request.TargetId == callerId)
            .ExecuteDeleteAsync(cancellationToken);
        return removed == 1 ? new FollowCommandResult.Removed() : new FollowCommandResult.NotFound();
    }

    public async Task<bool> SetPrivateAsync(Guid userId, bool isPrivate, CancellationToken cancellationToken)
    {
        if (!await IsActiveAsync(userId, cancellationToken))
            return false;

        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.ReadCommitted, cancellationToken);
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE dbo.UserSettings WITH (UPDLOCK, SERIALIZABLE)
            SET IsPrivate = {isPrivate}, UpdatedAtUtc = SYSUTCDATETIME()
            WHERE UserId = {userId};
            IF @@ROWCOUNT = 0
                INSERT dbo.UserSettings(UserId, IsPrivate) VALUES ({userId}, {isPrivate});
            """, cancellationToken);
        if (!isPrivate)
            await ApprovePendingAsync(userId, cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    /// <summary>Turns every pending request into a follow. Callers own the surrounding transaction.</summary>
    internal Task ApprovePendingAsync(Guid userId, CancellationToken cancellationToken) =>
        db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT dbo.UserFollows(FollowerId, FollowedId)
            SELECT request.RequesterId, request.TargetId
            FROM dbo.FollowRequests AS request
            JOIN dbo.AspNetUsers AS requester ON requester.Id = request.RequesterId
            WHERE request.TargetId = {userId}
              AND requester.IsSuspended = 0
              AND NOT EXISTS (
                  SELECT 1 FROM dbo.UserBlocks AS block WITH (UPDLOCK, HOLDLOCK)
                  WHERE (block.BlockerId = request.RequesterId AND block.BlockedId = request.TargetId)
                     OR (block.BlockerId = request.TargetId AND block.BlockedId = request.RequesterId))
              AND NOT EXISTS (
                  SELECT 1 FROM dbo.UserFollows AS existing WITH (UPDLOCK, HOLDLOCK)
                  WHERE existing.FollowerId = request.RequesterId AND existing.FollowedId = request.TargetId);
            DELETE dbo.FollowRequests WHERE TargetId = {userId};
            """, cancellationToken);

    private async Task<FollowCommandResult?> BlockedResultAsync(
        Guid callerId, Guid targetId, CancellationToken cancellationToken) =>
        await db.StateAsync(callerId, targetId, cancellationToken) switch
        {
            BlockState.ViewerBlockedTarget => new FollowCommandResult.Blocked(),
            BlockState.TargetBlockedViewer => new FollowCommandResult.NotFound(),
            _ => null
        };

    private async Task<bool> CanSeeRelationshipsAsync(Guid targetId, Guid? callerId, CancellationToken cancellationToken)
    {
        if (callerId is Guid caller && await db.UserBlocks.Between(caller, targetId).AnyAsync(cancellationToken))
            return false;

        var target = await db.Users.AsNoTracking()
            .Where(user => user.Id == targetId)
            .Select(user => new
            {
                user.IsSuspended,
                IsPrivate = db.UserSettings.Any(settings => settings.UserId == user.Id && settings.IsPrivate)
            })
            .SingleOrDefaultAsync(cancellationToken);
        if (target is null || target.IsSuspended)
            return false;
        if (!target.IsPrivate || callerId == targetId)
            return true;
        return callerId is Guid viewer && await db.UserFollows.AnyAsync(
            follow => follow.FollowerId == viewer && follow.FollowedId == targetId, cancellationToken);
    }

    private async Task<FollowCommandResult> ResolveAfterContentionAsync(
        Guid callerId, Guid targetId, CancellationToken cancellationToken)
    {
        if (await BlockedResultAsync(callerId, targetId, cancellationToken) is { } blocked)
            return blocked;
        if (await db.UserFollows.AnyAsync(
                follow => follow.FollowerId == callerId && follow.FollowedId == targetId, cancellationToken))
            return new FollowCommandResult.Status(FollowRelationship.Following);
        if (await db.FollowRequests.AnyAsync(
                request => request.RequesterId == callerId && request.TargetId == targetId, cancellationToken))
            return new FollowCommandResult.Status(FollowRelationship.Requested);
        // The follow lost to a concurrent block cleanup. Treat it as the target being unavailable.
        return new FollowCommandResult.NotFound();
    }

    private Task<bool> IsActiveAsync(Guid userId, CancellationToken cancellationToken) =>
        db.Users.AnyAsync(user => user.Id == userId && !user.IsSuspended && user.UserName != null, cancellationToken);
}

public abstract record FollowCommandResult
{
    private FollowCommandResult()
    {
    }

    public sealed record Status(string State) : FollowCommandResult;
    public sealed record Removed : FollowCommandResult;
    public sealed record Self : FollowCommandResult;
    public sealed record NotFound : FollowCommandResult;
    public sealed record Unavailable : FollowCommandResult;
    public sealed record Blocked : FollowCommandResult;
}
