using Microsoft.EntityFrameworkCore;
using SocialWorld.Api.Follows;
using SocialWorld.Api.Posts;
using SocialWorld.Infrastructure.Persistence;

namespace SocialWorld.Api.Feed;

public sealed class FeedService(SocialWorldDbContext db, FeedPaging paging)
{
    public async Task<FollowPage<PostView>?> ReadAsync(Guid viewerId, FeedPosition? position, int take, CancellationToken cancellationToken)
    {
        if (!await db.Users.AnyAsync(user => user.Id == viewerId && !user.IsSuspended, cancellationToken))
            return null;
        var query = db.VisiblePosts(viewerId, false).Where(post => post.ArchivedAtUtc == null
            && (post.UserId == viewerId || db.UserFollows.Any(follow => follow.FollowerId == viewerId && follow.FollowedId == post.UserId)));
        if (position is { } cursor)
            query = query.Where(post => post.CreatedAtUtc < cursor.CreatedAtUtc
                || (post.CreatedAtUtc == cursor.CreatedAtUtc && post.Id.CompareTo(cursor.Id) < 0));
        var items = await PostProjection.ReadAsync(db,
            query.OrderByDescending(post => post.CreatedAtUtc).ThenByDescending(post => post.Id).Take(take + 1),
            viewerId, cancellationToken);
        var hasMore = items.Count > take;
        if (hasMore) items.RemoveAt(items.Count - 1);
        var next = hasMore && items.Count > 0
            ? paging.Encode(new FeedPosition(items[^1].CreatedAtUtc, items[^1].Id), viewerId, take) : null;
        return new FollowPage<PostView>(items, next, hasMore);
    }
}
