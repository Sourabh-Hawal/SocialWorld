using System.Data;
using Microsoft.EntityFrameworkCore;
using SocialWorld.Api.Follows;
using SocialWorld.Api.Notifications;
using SocialWorld.Api.Posts;
using SocialWorld.Api.Privacy;
using SocialWorld.Infrastructure.Persistence;
using SocialWorld.Infrastructure.Persistence.Engagement;
using SocialWorld.Infrastructure.Persistence.Notifications;

namespace SocialWorld.Api.Engagement;

public sealed class EngagementService(
    SocialWorldDbContext db,
    EngagementPaging paging,
    TimeProvider clock,
    NotificationWriter notifications)
{
    public async Task<PostEngagement?> ReadAsync(Guid postId, Guid? viewer, CancellationToken ct)
    {
        var likes = db.VisiblePostLikes(viewer);
        var comments = db.VisibleComments(viewer);
        return await db.VisiblePosts(viewer, true).Where(post => post.Id == postId)
            .Select(post => new PostEngagement(likes.Count(like => like.PostId == post.Id),
                comments.Count(comment => comment.PostId == post.Id),
                viewer != null && likes.Any(like => like.PostId == post.Id && like.UserId == viewer),
                viewer != null && db.SavedPosts.Any(saved => saved.PostId == post.Id && saved.UserId == viewer)))
            .SingleOrDefaultAsync(ct);
    }

    public Task<InteractionStatus> SetPostAsync(Guid caller, Guid postId, bool save, bool add, CancellationToken ct) =>
        WriteAsync(async () =>
        {
            if (!await ActiveAsync(caller, ct)) return InteractionStatus.Unavailable;
            // Removing one's own saved row never discloses whether an unavailable post still exists.
            if (save && !add)
            {
                await db.SavedPosts.Where(row => row.UserId == caller && row.PostId == postId).ExecuteDeleteAsync(ct);
                return InteractionStatus.Ok;
            }
            if (!await WritablePostAsync(postId, caller, ct)) return InteractionStatus.NotFound;
            var now = clock.GetUtcNow().UtcDateTime;
            if (save)
                await db.Database.ExecuteSqlInterpolatedAsync($"""
                    INSERT dbo.SavedPosts(UserId,PostId,CreatedAtUtc)
                    SELECT {caller},{postId},{now} WHERE NOT EXISTS (
                        SELECT 1 FROM dbo.SavedPosts WITH (UPDLOCK,HOLDLOCK) WHERE UserId={caller} AND PostId={postId});
                    """, ct);
            else if (add)
            {
                var inserted = await db.Database.ExecuteSqlInterpolatedAsync($"""
                    INSERT dbo.PostLikes(PostId,UserId,CreatedAtUtc)
                    SELECT {postId},{caller},{now} WHERE NOT EXISTS (
                        SELECT 1 FROM dbo.PostLikes WITH (UPDLOCK,HOLDLOCK) WHERE PostId={postId} AND UserId={caller});
                    """, ct);
                if (inserted > 0)
                {
                    var authorId = await db.Posts.AsNoTracking()
                        .Where(post => post.Id == postId).Select(post => post.UserId).SingleAsync(ct);
                    await notifications.AddAsync(authorId, caller, NotificationKinds.PostLike, postId, null, ct);
                }
            }
            else
                await db.PostLikes.Where(row => row.PostId == postId && row.UserId == caller).ExecuteDeleteAsync(ct);
            return InteractionStatus.Ok;
        }, InteractionStatus.Conflict, ct);

    public async Task<FollowPage<LikerView>?> LikesAsync(Guid postId, Guid? viewer, FollowCursor? cursor, int take, CancellationToken ct)
    {
        if (!await db.VisiblePosts(viewer, true).AnyAsync(post => post.Id == postId, ct)) return null;
        var query = db.VisiblePostLikes(viewer).Where(like => like.PostId == postId);
        if (cursor is { } position)
            query = query.Where(like => like.CreatedAtUtc < position.CreatedAtUtc
                || (like.CreatedAtUtc == position.CreatedAtUtc && like.UserId.CompareTo(position.Id) < 0));
        var rows = await query.OrderByDescending(like => like.CreatedAtUtc).ThenByDescending(like => like.UserId)
            .Take(take + 1).Select(like => new LikerView(like.UserId, like.User.UserName!, like.User.DisplayName, like.CreatedAtUtc)).ToListAsync(ct);
        var more = rows.Count > take;
        if (more) rows.RemoveAt(rows.Count - 1);
        return new FollowPage<LikerView>(rows, more ? paging.Encode(new FollowCursor(rows[^1].CreatedAtUtc, rows[^1].UserId), "likes", postId, viewer, take) : null, more);
    }

    public async Task<FollowPage<CommentView>?> CommentsAsync(Guid postId, Guid? viewer, FollowCursor? cursor, int take, CancellationToken ct)
    {
        if (!await db.VisiblePosts(viewer, true).AnyAsync(post => post.Id == postId, ct)) return null;
        var active = db.VisibleComments(viewer);
        // A hidden/deleted parent is a content-free tombstone only when it anchors a visible reply.
        var query = db.Comments.AsNoTracking().Where(comment => comment.PostId == postId
            && (active.Any(item => item.Id == comment.Id) || active.Any(reply => reply.ParentCommentId == comment.Id)));
        if (cursor is { } position)
            query = query.Where(comment => comment.CreatedAtUtc < position.CreatedAtUtc
                || (comment.CreatedAtUtc == position.CreatedAtUtc && comment.Id.CompareTo(position.Id) < 0));
        var rows = await ProjectCommentsAsync(query.OrderByDescending(comment => comment.CreatedAtUtc).ThenByDescending(comment => comment.Id).Take(take + 1), viewer, ct);
        var more = rows.Count > take;
        if (more) rows.RemoveAt(rows.Count - 1);
        return new FollowPage<CommentView>(rows, more ? paging.Encode(new FollowCursor(rows[^1].CreatedAtUtc, rows[^1].Id), "comments", postId, viewer, take) : null, more);
    }

    public Task<CommentResult> CreateAsync(Guid caller, Guid postId, string body, Guid? parentId, CancellationToken ct) =>
        WriteAsync(async () =>
        {
            if (!await ActiveAsync(caller, ct)) return new CommentResult(InteractionStatus.Unavailable);
            if (!await WritablePostAsync(postId, caller, ct)) return new CommentResult(InteractionStatus.NotFound);
            // Phase 11 uses top-level comments with one reply level; no cyclic or unbounded threads.
            if (parentId is Guid parent && !await db.VisibleComments(caller).AnyAsync(
                    comment => comment.Id == parent && comment.PostId == postId && comment.ParentCommentId == null, ct))
                return new CommentResult(InteractionStatus.InvalidParent);
            var now = clock.GetUtcNow().UtcDateTime;
            var comment = new Comment { Id = Guid.NewGuid(), PostId = postId, UserId = caller, ParentCommentId = parentId,
                Body = body, CreatedAtUtc = now, UpdatedAtUtc = now };
            db.Comments.Add(comment);
            await db.SaveChangesAsync(ct);
            var authorId = await db.Posts.AsNoTracking()
                .Where(post => post.Id == postId).Select(post => post.UserId).SingleAsync(ct);
            await notifications.AddAsync(authorId, caller, NotificationKinds.Comment, postId, comment.Id, ct);
            if (parentId is Guid replyParent)
            {
                var parentAuthor = await db.Comments.AsNoTracking()
                    .Where(row => row.Id == replyParent).Select(row => row.UserId).SingleAsync(ct);
                await notifications.AddAsync(parentAuthor, caller, NotificationKinds.Reply, postId, comment.Id, ct);
            }
            return new CommentResult(InteractionStatus.Ok, (await ProjectCommentsAsync(db.Comments.Where(row => row.Id == comment.Id), caller, ct)).Single());
        }, new CommentResult(InteractionStatus.Conflict), ct);

    public Task<CommentResult> EditAsync(Guid caller, Guid commentId, string body, byte[] version, CancellationToken ct) =>
        WriteAsync(async () =>
        {
            if (!await ActiveAsync(caller, ct)) return new CommentResult(InteractionStatus.Unavailable);
            await LockCommentAsync(commentId, ct);
            var comment = await db.VisibleComments(caller).SingleOrDefaultAsync(row => row.Id == commentId && row.UserId == caller, ct);
            if (comment is null || !await WritablePostAsync(comment.PostId, caller, ct)) return new CommentResult(InteractionStatus.NotFound);
            var now = clock.GetUtcNow().UtcDateTime;
            var updated = await db.Comments.Where(row => row.Id == commentId && row.UserId == caller && row.PostId == comment.PostId
                    && row.RowVersion == version && row.DeletedAtUtc == null)
                .ExecuteUpdateAsync(setters => setters.SetProperty(row => row.Body, body).SetProperty(row => row.UpdatedAtUtc, now), ct);
            if (updated == 0) return new CommentResult(InteractionStatus.Stale);
            return new CommentResult(InteractionStatus.Ok, (await ProjectCommentsAsync(db.Comments.Where(row => row.Id == commentId), caller, ct)).Single());
        }, new CommentResult(InteractionStatus.Conflict), ct);

    public Task<InteractionStatus> DeleteAsync(Guid caller, Guid commentId, CancellationToken ct) =>
        WriteAsync(async () =>
        {
            if (!await ActiveAsync(caller, ct)) return InteractionStatus.Unavailable;
            await LockCommentAsync(commentId, ct);
            var comment = await db.VisibleComments(caller).SingleOrDefaultAsync(row => row.Id == commentId && row.UserId == caller, ct);
            if (comment is null || !await WritablePostAsync(comment.PostId, caller, ct)) return InteractionStatus.NotFound;
            var now = clock.GetUtcNow().UtcDateTime;
            await db.Comments.Where(row => row.Id == commentId && row.UserId == caller && row.DeletedAtUtc == null).ExecuteUpdateAsync(setters =>
                setters.SetProperty(row => row.DeletedAtUtc, now).SetProperty(row => row.UpdatedAtUtc, now).SetProperty(row => row.Body, ""), ct);
            return InteractionStatus.Ok;
        }, InteractionStatus.Conflict, ct);

    public Task<InteractionStatus> SetCommentLikeAsync(Guid caller, Guid commentId, bool add, CancellationToken ct) =>
        WriteAsync(async () =>
        {
            if (!await ActiveAsync(caller, ct)) return InteractionStatus.Unavailable;
            await LockCommentAsync(commentId, ct);
            var comment = await db.VisibleComments(caller).SingleOrDefaultAsync(row => row.Id == commentId, ct);
            if (comment is null || !await WritablePostAsync(comment.PostId, caller, ct)) return InteractionStatus.NotFound;
            var now = clock.GetUtcNow().UtcDateTime;
            if (add)
                await db.Database.ExecuteSqlInterpolatedAsync($"""
                    INSERT dbo.CommentLikes(CommentId,UserId,CreatedAtUtc)
                    SELECT {commentId},{caller},{now} WHERE NOT EXISTS (
                        SELECT 1 FROM dbo.CommentLikes WITH (UPDLOCK,HOLDLOCK) WHERE CommentId={commentId} AND UserId={caller});
                    """, ct);
            else
                await db.CommentLikes.Where(row => row.CommentId == commentId && row.UserId == caller).ExecuteDeleteAsync(ct);
            return InteractionStatus.Ok;
        }, InteractionStatus.Conflict, ct);

    public async Task<FollowPage<PostView>?> SavedAsync(Guid caller, FollowCursor? cursor, int take, CancellationToken ct)
    {
        if (!await ActiveAsync(caller, ct)) return null;
        var visible = db.VisiblePosts(caller, false).Where(post => post.ArchivedAtUtc == null);
        var query = db.SavedPosts.AsNoTracking().Where(saved => saved.UserId == caller && visible.Any(post => post.Id == saved.PostId));
        if (cursor is { } position)
            query = query.Where(saved => saved.CreatedAtUtc < position.CreatedAtUtc
                || (saved.CreatedAtUtc == position.CreatedAtUtc && saved.PostId.CompareTo(position.Id) < 0));
        var rows = await query.OrderByDescending(saved => saved.CreatedAtUtc).ThenByDescending(saved => saved.PostId)
            .Take(take + 1).Select(saved => new { saved.PostId, saved.CreatedAtUtc }).ToListAsync(ct);
        var more = rows.Count > take;
        if (more) rows.RemoveAt(rows.Count - 1);
        var ids = rows.Select(row => row.PostId).ToArray();
        var views = ids.Length == 0 ? [] : await PostProjection.ReadAsync(db, visible.Where(post => ids.Contains(post.Id)), caller, ct);
        var byId = views.ToDictionary(post => post.Id);
        var items = rows.Where(row => byId.ContainsKey(row.PostId)).Select(row => byId[row.PostId]).ToArray();
        var next = more ? paging.Encode(new FollowCursor(rows[^1].CreatedAtUtc, rows[^1].PostId), "saved", caller, caller, take) : null;
        return new FollowPage<PostView>(items, next, more);
    }

    private async Task<List<CommentView>> ProjectCommentsAsync(IQueryable<Comment> query, Guid? viewer, CancellationToken ct)
    {
        var active = db.VisibleComments(viewer);
        var likes = db.VisibleCommentLikes(viewer);
        var rows = await query.Select(comment => new
        {
            comment.Id, comment.PostId, comment.UserId, Username = comment.User.UserName, comment.User.DisplayName,
            comment.ParentCommentId, comment.Body, comment.CreatedAtUtc, comment.UpdatedAtUtc, comment.RowVersion,
            Visible = active.Any(item => item.Id == comment.Id),
            Count = likes.Count(like => like.CommentId == comment.Id),
            Liked = viewer != null && likes.Any(like => like.CommentId == comment.Id && like.UserId == viewer)
        }).ToListAsync(ct);
        return rows.Select(row => new CommentView(row.Id, row.PostId, row.Visible ? row.UserId : null,
            row.Visible ? row.Username : null, row.Visible ? row.DisplayName : null, row.ParentCommentId,
            row.Visible ? row.Body : null, row.CreatedAtUtc, row.UpdatedAtUtc, row.Visible ? Convert.ToBase64String(row.RowVersion) : null,
            !row.Visible, row.Visible ? row.Count : 0, row.Visible && row.Liked)).ToList();
    }

    private Task<bool> ActiveAsync(Guid caller, CancellationToken ct) => db.Users.AnyAsync(user => user.Id == caller && !user.IsSuspended, ct);
    private Task<int> LockCommentAsync(Guid commentId, CancellationToken ct) =>
        db.Database.ExecuteSqlInterpolatedAsync($"SELECT Id FROM dbo.Comments WITH (UPDLOCK,HOLDLOCK) WHERE Id={commentId};", ct);
    private Task<bool> WritablePostAsync(Guid postId, Guid caller, CancellationToken ct) =>
        db.VisiblePosts(caller, false).AnyAsync(post => post.Id == postId && post.ArchivedAtUtc == null, ct);

    private async Task<T> WriteAsync<T>(Func<Task<T>> operation, T conflict, CancellationToken ct)
    {
        try
        {
            return await db.RetryOnDeadlockAsync(async () =>
            {
                // Hold visibility reads through the write so a concurrent block/archive cannot authorize stale writes.
                await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
                var result = await operation();
                await transaction.CommitAsync(ct);
                await notifications.FlushAsync(ct);
                return result;
            }, ct);
        }
        catch (Exception exception) when (BlockQueries.IsDeadlock(exception))
        {
            return conflict;
        }
    }
}
