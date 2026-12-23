using Microsoft.EntityFrameworkCore;
using SocialWorld.Api.Privacy;
using SocialWorld.Infrastructure.Persistence;
using SocialWorld.Infrastructure.Persistence.Posts;

namespace SocialWorld.Api.Posts;

/// <summary>Shared visibility for posts and their media. Owner always wins for non-deleted rows.</summary>
public static class ContentAccess
{
    public static IQueryable<Post> VisiblePosts(this SocialWorldDbContext db, Guid? viewerId, bool includeArchivedForOwner)
    {
        var query = db.Posts.AsNoTracking().Where(post => post.DeletedAtUtc == null && !post.User.IsSuspended);
        if (viewerId is Guid viewer)
        {
            query = query.Where(post =>
                !db.UserBlocks.Any(block =>
                    (block.BlockerId == viewer && block.BlockedId == post.UserId)
                    || (block.BlockerId == post.UserId && block.BlockedId == viewer)));
            query = query.Where(post =>
                post.UserId == viewer
                || (post.ArchivedAtUtc == null
                    && (!db.UserSettings.Any(settings => settings.UserId == post.UserId && settings.IsPrivate)
                        || db.UserFollows.Any(follow => follow.FollowerId == viewer && follow.FollowedId == post.UserId))));
            if (!includeArchivedForOwner)
                query = query.Where(post => post.ArchivedAtUtc == null || post.UserId == viewer);
        }
        else
        {
            query = query.Where(post =>
                post.ArchivedAtUtc == null
                && !db.UserSettings.Any(settings => settings.UserId == post.UserId && settings.IsPrivate));
        }

        return query;
    }

    /// <summary>
    /// Public discovery: currently public, active, non-archived posts allowed by both block directions.
    /// Private posts are excluded even for the owner or an accepted follower.
    /// </summary>
    public static IQueryable<Post> PublicDiscoveryPosts(this SocialWorldDbContext db, Guid viewerId) =>
        db.VisiblePosts(viewerId, includeArchivedForOwner: false)
            .Where(post => post.ArchivedAtUtc == null
                && !db.UserSettings.Any(settings => settings.UserId == post.UserId && settings.IsPrivate));

    public static async Task<bool> CanViewPostAsync(
        this SocialWorldDbContext db, Post post, Guid? viewerId, CancellationToken cancellationToken)
    {
        if (post.DeletedAtUtc is not null)
            return false;
        var author = await db.Users.AsNoTracking()
            .Where(user => user.Id == post.UserId)
            .Select(user => new { user.IsSuspended })
            .SingleOrDefaultAsync(cancellationToken);
        if (author is null || author.IsSuspended)
            return false;
        if (viewerId == post.UserId)
            return true;
        if (post.ArchivedAtUtc is not null)
            return false;
        if (viewerId is Guid viewer)
        {
            if (await db.UserBlocks.Between(viewer, post.UserId).AnyAsync(cancellationToken))
                return false;
            var isPrivate = await db.UserSettings.AnyAsync(
                settings => settings.UserId == post.UserId && settings.IsPrivate, cancellationToken);
            if (!isPrivate)
                return true;
            return await db.UserFollows.AnyAsync(
                follow => follow.FollowerId == viewer && follow.FollowedId == post.UserId, cancellationToken);
        }

        return !await db.UserSettings.AnyAsync(
            settings => settings.UserId == post.UserId && settings.IsPrivate, cancellationToken);
    }
}
