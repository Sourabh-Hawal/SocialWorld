using Microsoft.EntityFrameworkCore;
using SocialWorld.Api.Engagement;
using SocialWorld.Api.Posts;
using SocialWorld.Api.Search;
using SocialWorld.Infrastructure.Persistence;
using SocialWorld.Infrastructure.Persistence.Posts;
using SocialWorld.Infrastructure.Persistence.Profiles;

namespace SocialWorld.Api.Explore;

public sealed class ExploreService(SocialWorldDbContext db, ExplorePaging paging, TimeProvider clock)
{
    public async Task<ExplorePage?> ReadAsync(Guid viewer, ExploreCursor? cursor, int take, CancellationToken ct)
    {
        if (!await db.Users.AnyAsync(user => user.Id == viewer && !user.IsSuspended, ct))
            return null;

        var now = clock.GetUtcNow().UtcDateTime;
        var popularCutoff = ExploreRules.PopularCutoffUtc(now);
        var likes = db.VisiblePostLikes(viewer);
        var discovery = db.PublicDiscoveryPosts(viewer)
            .Where(post => post.CreatedAtUtc >= popularCutoff);

        var ranked = discovery.Select(post => new
        {
            Post = post,
            Score = likes.Count(like => like.PostId == post.Id)
        });
        if (cursor is { } position)
        {
            ranked = ranked.Where(row =>
                row.Score < position.Score
                || (row.Score == position.Score && row.Post.CreatedAtUtc < position.CreatedAtUtc)
                || (row.Score == position.Score
                    && row.Post.CreatedAtUtc == position.CreatedAtUtc
                    && row.Post.Id.CompareTo(position.Id) < 0));
        }

        var pageRows = await ranked
            .OrderByDescending(row => row.Score)
            .ThenByDescending(row => row.Post.CreatedAtUtc)
            .ThenByDescending(row => row.Post.Id)
            .Take(take + 1)
            .Select(row => new { row.Post.Id, row.Post.CreatedAtUtc, row.Score })
            .ToListAsync(ct);

        var more = pageRows.Count > take;
        if (more)
            pageRows.RemoveAt(pageRows.Count - 1);

        var ids = pageRows.Select(row => row.Id).ToArray();
        var postsQuery = db.Posts.AsNoTracking().Where(post => ids.Contains(post.Id));
        var posts = await PostProjection.ReadAsync(db, postsQuery, viewer, ct);
        var ordered = ids.Select(id => posts.Single(post => post.Id == id)).ToList();
        var next = more && pageRows.Count > 0
            ? paging.Encode(
                new ExploreCursor(pageRows[^1].Score, pageRows[^1].CreatedAtUtc, pageRows[^1].Id),
                viewer,
                take)
            : null;

        IReadOnlyList<HashtagView> hashtags = [];
        IReadOnlyList<ExploreSuggestionView> suggestions = [];
        if (cursor is null)
        {
            hashtags = await TrendsAsync(viewer, ExploreRules.TrendCutoffUtc(now), ct);
            suggestions = await SuggestionsAsync(viewer, popularCutoff, ct);
        }

        return new ExplorePage(ordered, hashtags, suggestions, next, more);
    }

    private async Task<IReadOnlyList<HashtagView>> TrendsAsync(Guid viewer, DateTime trendCutoff, CancellationToken ct)
    {
        var posts = db.PublicDiscoveryPosts(viewer).Where(post => post.CreatedAtUtc >= trendCutoff);
        var rows = await db.Hashtags.AsNoTracking()
            .Select(tag => new
            {
                tag.Name,
                tag.NormalizedName,
                Count = db.PostHashtags.Count(link =>
                    link.HashtagId == tag.Id && posts.Any(post => post.Id == link.PostId))
            })
            .Where(row => row.Count > 0)
            .OrderByDescending(row => row.Count)
            .ThenBy(row => row.NormalizedName)
            .Take(ExploreRules.MaxTrends)
            .ToListAsync(ct);
        return rows.Select(row => new HashtagView(row.Name, row.Count)).ToArray();
    }

    private async Task<IReadOnlyList<ExploreSuggestionView>> SuggestionsAsync(
        Guid viewer, DateTime popularCutoff, CancellationToken ct)
    {
        var posts = db.PublicDiscoveryPosts(viewer).Where(post => post.CreatedAtUtc >= popularCutoff);
        var rows = await db.Users.AsNoTracking()
            .Where(user => user.Id != viewer
                && !user.IsSuspended
                && user.UserName != null
                && !db.UserSettings.Any(settings => settings.UserId == user.Id && settings.IsPrivate)
                && !db.UserBlocks.Any(block =>
                    (block.BlockerId == viewer && block.BlockedId == user.Id)
                    || (block.BlockedId == viewer && block.BlockerId == user.Id))
                && !db.UserFollows.Any(follow => follow.FollowerId == viewer && follow.FollowedId == user.Id)
                && posts.Any(post => post.UserId == user.Id))
            .Select(user => new
            {
                user.Id,
                Username = user.UserName!,
                user.DisplayName,
                user.CreatedAtUtc,
                RecentPublicPostCount = posts.Count(post => post.UserId == user.Id),
                Avatar = db.UserProfiles
                    .Where(profile => profile.UserId == user.Id
                        && profile.AvatarAsset != null
                        && profile.AvatarAsset.ProcessingStatus == MediaProcessingStatus.Finalized)
                    .Select(profile => profile.AvatarAssetId)
                    .FirstOrDefault()
            })
            .OrderByDescending(row => row.RecentPublicPostCount)
            .ThenByDescending(row => row.CreatedAtUtc)
            .ThenByDescending(row => row.Id)
            .Take(ExploreRules.MaxSuggestions)
            .ToListAsync(ct);

        return rows.Select(row => new ExploreSuggestionView(
            row.Id,
            row.Username,
            row.DisplayName,
            row.Avatar is Guid avatar ? $"/api/media/{avatar:D}" : null,
            row.RecentPublicPostCount)).ToArray();
    }
}
