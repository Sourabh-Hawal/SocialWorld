using Microsoft.EntityFrameworkCore;
using SocialWorld.Api.Engagement;
using SocialWorld.Infrastructure.Persistence;
using SocialWorld.Infrastructure.Persistence.Posts;
using SocialWorld.Infrastructure.Persistence.Profiles;

namespace SocialWorld.Api.Posts;

/// <summary>Caller-filtered post projection in four batched reads, including engagement aggregates.</summary>
public static class PostProjection
{
    public static async Task<List<PostView>> ReadAsync(
        SocialWorldDbContext db, IQueryable<Post> query, Guid? viewer, CancellationToken cancellationToken)
    {
        var likes = db.VisiblePostLikes(viewer);
        var comments = db.VisibleComments(viewer);
        var rows = await query.Select(post => new
        {
            post.Id, post.UserId, post.Kind, Username = post.User.UserName!, post.User.DisplayName,
            post.Caption, post.Location, post.CreatedAtUtc, post.UpdatedAtUtc, post.ArchivedAtUtc, post.RowVersion,
            ViewCount = post.Kind == PostKind.Reel ? db.ReelViews.Count(view => view.PostId == post.Id && !view.Viewer.IsSuspended
                && !db.UserBlocks.Any(block => (block.BlockerId == post.UserId && block.BlockedId == view.ViewerId)
                    || (block.BlockedId == post.UserId && block.BlockerId == view.ViewerId))) : 0,
            Engagement = new PostEngagement(likes.Count(like => like.PostId == post.Id),
                comments.Count(comment => comment.PostId == post.Id),
                viewer != null && likes.Any(like => like.PostId == post.Id && like.UserId == viewer),
                viewer != null && db.SavedPosts.Any(saved => saved.PostId == post.Id && saved.UserId == viewer))
        }).ToListAsync(cancellationToken);
        if (rows.Count == 0)
            return [];
        var ids = rows.Select(row => row.Id).ToArray();
        var media = await db.PostMedia.AsNoTracking()
            .Where(item => ids.Contains(item.PostId) && item.Asset.ProcessingStatus == MediaProcessingStatus.Finalized)
            .OrderBy(item => item.Position)
            .Select(item => new { item.PostId, View = new PostMediaView(item.AssetId, item.Position, item.AltText,
                $"/api/media/{item.AssetId:D}", item.Asset.ContentType, item.Asset.Width, item.Asset.Height, item.Asset.DurationSeconds) })
            .ToListAsync(cancellationToken);
        var hashtags = await db.PostHashtags.AsNoTracking().Where(link => ids.Contains(link.PostId))
            .OrderBy(link => link.Hashtag.NormalizedName)
            .Select(link => new { link.PostId, link.Hashtag.Name }).ToListAsync(cancellationToken);
        var tags = await db.PostUserTags.AsNoTracking()
            .Where(tag => ids.Contains(tag.PostId) && !tag.TaggedUser.IsSuspended
                && (viewer == null || !db.UserBlocks.Any(block =>
                    (block.BlockerId == viewer && block.BlockedId == tag.TaggedUserId)
                    || (block.BlockedId == viewer && block.BlockerId == tag.TaggedUserId))))
            .OrderBy(tag => tag.TaggedUser.UserName)
            .Select(tag => new { tag.PostId, View = new PostTagView(tag.TaggedUserId, tag.TaggedUser.UserName!, tag.TaggedUser.DisplayName) })
            .ToListAsync(cancellationToken);
        var mediaByPost = media.ToLookup(item => item.PostId, item => item.View);
        var hashtagsByPost = hashtags.ToLookup(item => item.PostId, item => item.Name);
        var tagsByPost = tags.ToLookup(item => item.PostId, item => item.View);
        return rows.Select(row => new PostView(row.Id, row.UserId, row.Username, row.DisplayName,
            row.Kind == PostKind.Reel ? "reel" : "image",
            row.Caption, row.Location, row.CreatedAtUtc, row.UpdatedAtUtc, row.ArchivedAtUtc != null,
            Convert.ToBase64String(row.RowVersion), mediaByPost[row.Id].ToArray(), hashtagsByPost[row.Id].ToArray(),
            tagsByPost[row.Id].ToArray(), row.Engagement, row.ViewCount)).ToList();
    }
}
