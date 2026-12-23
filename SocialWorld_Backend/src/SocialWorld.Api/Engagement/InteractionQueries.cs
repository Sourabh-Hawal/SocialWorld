using Microsoft.EntityFrameworkCore;
using SocialWorld.Infrastructure.Persistence;
using SocialWorld.Infrastructure.Persistence.Engagement;

namespace SocialWorld.Api.Engagement;

public static class InteractionQueries
{
    public static IQueryable<PostLike> VisiblePostLikes(this SocialWorldDbContext db, Guid? viewer) =>
        db.PostLikes.AsNoTracking().Where(like => !like.User.IsSuspended
            && (viewer == null || !db.UserBlocks.Any(block =>
                (block.BlockerId == viewer && block.BlockedId == like.UserId)
                || (block.BlockedId == viewer && block.BlockerId == like.UserId))));

    public static IQueryable<Comment> VisibleComments(this SocialWorldDbContext db, Guid? viewer) =>
        db.Comments.AsNoTracking().Where(comment => comment.DeletedAtUtc == null && !comment.User.IsSuspended
            && (viewer == null || !db.UserBlocks.Any(block =>
                (block.BlockerId == viewer && block.BlockedId == comment.UserId)
                || (block.BlockedId == viewer && block.BlockerId == comment.UserId))));

    public static IQueryable<CommentLike> VisibleCommentLikes(this SocialWorldDbContext db, Guid? viewer) =>
        db.CommentLikes.AsNoTracking().Where(like => !like.User.IsSuspended
            && (viewer == null || !db.UserBlocks.Any(block =>
                (block.BlockerId == viewer && block.BlockedId == like.UserId)
                || (block.BlockedId == viewer && block.BlockerId == like.UserId))));
}
