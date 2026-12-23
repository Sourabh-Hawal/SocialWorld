using Microsoft.EntityFrameworkCore;
using SocialWorld.Api.Follows;
using SocialWorld.Infrastructure.Persistence;

namespace SocialWorld.Api.Privacy;

public sealed class BlockService(SocialWorldDbContext db, TimeProvider clock)
{
    public async Task<FollowCommandResult> BlockAsync(Guid callerId, Guid targetId, CancellationToken cancellationToken)
    {
        if (callerId == targetId)
            return new FollowCommandResult.Self();
        if (!await IsActiveAsync(callerId, cancellationToken))
            return new FollowCommandResult.Unavailable();
        if (!await IsActiveAsync(targetId, cancellationToken))
            return new FollowCommandResult.NotFound();

        var now = clock.GetUtcNow().UtcDateTime;
        // Rows are always touched in the same order (blocks, follows, requests) and each pair in key order,
        // matching the follow writers so the two cannot deadlock on each other in the common case.
        var (low, high) = callerId.CompareTo(targetId) < 0 ? (callerId, targetId) : (targetId, callerId);
        try
        {
            return await db.RetryOnDeadlockAsync(async () =>
            {
                await using var transaction = await db.Database.BeginTransactionAsync(
                    System.Data.IsolationLevel.ReadCommitted, cancellationToken);
                await db.Database.ExecuteSqlInterpolatedAsync($"""
                    SELECT BlockerId
                    FROM dbo.UserBlocks WITH (UPDLOCK, HOLDLOCK)
                    WHERE (BlockerId = {low} AND BlockedId = {high})
                       OR (BlockerId = {high} AND BlockedId = {low})
                    ORDER BY BlockerId, BlockedId;
                    INSERT dbo.UserBlocks(BlockerId, BlockedId, CreatedAtUtc)
                    SELECT {callerId}, {targetId}, {now}
                    WHERE NOT EXISTS (
                        SELECT 1 FROM dbo.UserBlocks WITH (UPDLOCK, HOLDLOCK)
                        WHERE BlockerId = {callerId} AND BlockedId = {targetId});
                    DELETE dbo.UserFollows WHERE FollowerId = {low} AND FollowedId = {high};
                    DELETE dbo.UserFollows WHERE FollowerId = {high} AND FollowedId = {low};
                    DELETE dbo.FollowRequests WHERE RequesterId = {low} AND TargetId = {high};
                    DELETE dbo.FollowRequests WHERE RequesterId = {high} AND TargetId = {low};
                    """, cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return (FollowCommandResult)new FollowCommandResult.Removed();
            }, cancellationToken);
        }
        catch (Exception exception) when (BlockQueries.IsDeadlock(exception))
        {
            // After retries the caller's block may already exist from a prior attempt.
            if (await db.UserBlocks.AnyAsync(
                    block => block.BlockerId == callerId && block.BlockedId == targetId, cancellationToken))
                return new FollowCommandResult.Removed();
            throw;
        }
    }

    /// <summary>Unblocking never restores the follows or requests that the block removed.</summary>
    public async Task<FollowCommandResult> UnblockAsync(Guid callerId, Guid targetId, CancellationToken cancellationToken)
    {
        if (callerId == targetId)
            return new FollowCommandResult.Self();
        if (!await IsActiveAsync(callerId, cancellationToken))
            return new FollowCommandResult.Unavailable();
        if (!await db.Users.AnyAsync(user => user.Id == targetId, cancellationToken))
            return new FollowCommandResult.NotFound();

        await db.UserBlocks
            .Where(block => block.BlockerId == callerId && block.BlockedId == targetId)
            .ExecuteDeleteAsync(cancellationToken);
        return new FollowCommandResult.Removed();
    }

    public async Task<FollowPage<BlockedAccountItem>> ListAsync(
        Guid callerId, FollowCursor? cursor, int take, CancellationToken cancellationToken)
    {
        var query = db.UserBlocks.AsNoTracking()
            .Where(block => block.BlockerId == callerId && !block.Blocked.IsSuspended);
        if (cursor is { } position)
        {
            query = query.Where(block => block.CreatedAtUtc < position.CreatedAtUtc
                || (block.CreatedAtUtc == position.CreatedAtUtc && block.BlockedId.CompareTo(position.Id) < 0));
        }

        var rows = await query
            .OrderByDescending(block => block.CreatedAtUtc)
            .ThenByDescending(block => block.BlockedId)
            .Take(take + 1)
            .Select(block => new BlockedAccountItem(
                block.BlockedId, block.Blocked.UserName!, block.Blocked.DisplayName, block.CreatedAtUtc))
            .ToListAsync(cancellationToken);
        return FollowPaging.Page(rows, take, item => new FollowCursor(item.BlockedAtUtc, item.UserId));
    }

    private Task<bool> IsActiveAsync(Guid userId, CancellationToken cancellationToken) =>
        db.Users.AnyAsync(user => user.Id == userId && !user.IsSuspended && user.UserName != null, cancellationToken);
}
