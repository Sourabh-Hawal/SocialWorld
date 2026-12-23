using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SocialWorld.Infrastructure.Persistence;
using SocialWorld.Infrastructure.Persistence.Privacy;

namespace SocialWorld.Api.Privacy;

public enum BlockState
{
    None,
    ViewerBlockedTarget,
    TargetBlockedViewer
}

public static class BlockQueries
{
    public static IQueryable<UserBlock> Between(this DbSet<UserBlock> blocks, Guid first, Guid second) =>
        blocks.AsNoTracking().Where(block =>
            (block.BlockerId == first && block.BlockedId == second)
            || (block.BlockerId == second && block.BlockedId == first));

    /// <summary>A block in either direction hides the target; the viewer's own block wins so it can be undone.</summary>
    public static async Task<BlockState> StateAsync(
        this SocialWorldDbContext db, Guid viewerId, Guid targetId, CancellationToken cancellationToken)
    {
        if (viewerId == targetId)
            return BlockState.None;
        var blockers = await db.UserBlocks.Between(viewerId, targetId)
            .Select(block => block.BlockerId)
            .ToListAsync(cancellationToken);
        if (blockers.Contains(viewerId))
            return BlockState.ViewerBlockedTarget;
        return blockers.Count > 0 ? BlockState.TargetBlockedViewer : BlockState.None;
    }

    public static bool IsDeadlock(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is SqlException { Number: 1205 })
                return true;
        }

        return false;
    }

    /// <summary>Block and follow writes lock the same rows; a deadlock victim is retried from the start.</summary>
    public static async Task<T> RetryOnDeadlockAsync<T>(
        this SocialWorldDbContext db, Func<Task<T>> operation, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await operation();
            }
            catch (Exception exception) when (attempt < 6 && IsDeadlock(exception))
            {
                db.ChangeTracker.Clear();
                await Task.Delay(15 * attempt + Random.Shared.Next(0, 40), cancellationToken);
            }
        }
    }
}
