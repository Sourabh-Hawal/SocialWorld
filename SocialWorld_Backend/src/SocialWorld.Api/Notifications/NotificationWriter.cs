using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using SocialWorld.Api.Engagement;
using SocialWorld.Api.Posts;
using SocialWorld.Infrastructure.Persistence;
using SocialWorld.Infrastructure.Persistence.Notifications;
using SocialWorld.Infrastructure.Persistence.Profiles;

namespace SocialWorld.Api.Notifications;

/// <summary>Inserts notifications inside the caller's open transaction and pushes after commit.</summary>
public sealed class NotificationWriter(
    SocialWorldDbContext db,
    TimeProvider clock,
    IHubContext<NotificationsHub> hubs)
{
    private readonly HashSet<Guid> pendingRecipients = [];

    public async Task AddAsync(
        Guid recipientId,
        Guid actorId,
        byte kind,
        Guid? postId,
        Guid? commentId,
        CancellationToken ct,
        Guid? messageId = null)
    {
        if (recipientId == actorId || !NotificationKinds.IsKnown(kind))
            return;
        if (await db.UserBlocks.AnyAsync(block =>
                (block.BlockerId == recipientId && block.BlockedId == actorId)
                || (block.BlockerId == actorId && block.BlockedId == recipientId), ct))
            return;
        if (!await db.Users.AnyAsync(user => user.Id == recipientId && !user.IsSuspended, ct))
            return;
        if (!await db.Users.AnyAsync(user => user.Id == actorId && !user.IsSuspended, ct))
            return;

        var now = clock.GetUtcNow().UtcDateTime;
        db.Notifications.Add(new Notification
        {
            Id = Guid.NewGuid(),
            RecipientId = recipientId,
            ActorId = actorId,
            Kind = kind,
            PostId = postId,
            CommentId = commentId,
            MessageId = messageId,
            IsRead = false,
            CreatedAtUtc = now
        });
        await db.SaveChangesAsync(ct);
        pendingRecipients.Add(recipientId);
    }

    public async Task FlushAsync(CancellationToken ct)
    {
        var recipients = pendingRecipients.ToArray();
        pendingRecipients.Clear();
        foreach (var recipientId in recipients)
            await PublishUnreadAsync(recipientId, ct);
    }

    public async Task PublishUnreadAsync(Guid recipientId, CancellationToken ct)
    {
        try
        {
            var count = await EligibleUnreadQuery(recipientId).CountAsync(ct);
            await hubs.Clients.Group(NotificationsHub.Group(recipientId))
                .SendAsync("unreadCount", new UnreadCountView(count), ct);
        }
        catch
        {
            // Delivery is best-effort; SQL remains the source of truth.
        }
    }

    public async Task PublishCreatedAsync(Guid recipientId, NotificationView view, CancellationToken ct)
    {
        try
        {
            await hubs.Clients.Group(NotificationsHub.Group(recipientId))
                .SendAsync("notification", view, ct);
            await PublishUnreadAsync(recipientId, ct);
        }
        catch { }
    }

    internal IQueryable<Notification> EligibleUnreadQuery(Guid recipientId) =>
        EligibleQuery(recipientId).Where(row => !row.IsRead);

    internal IQueryable<Notification> EligibleQuery(Guid recipientId)
    {
        var posts = db.VisiblePosts(recipientId, includeArchivedForOwner: true);
        var comments = db.VisibleComments(recipientId);
        return db.Notifications.AsNoTracking()
            .Where(row => row.RecipientId == recipientId
                && (row.ActorId == null
                    || (db.Users.Any(user => user.Id == row.ActorId && !user.IsSuspended)
                        && !db.UserBlocks.Any(block =>
                            (block.BlockerId == recipientId && block.BlockedId == row.ActorId)
                            || (block.BlockerId == row.ActorId && block.BlockedId == recipientId))))
                && (row.PostId == null || posts.Any(post => post.Id == row.PostId))
                && (row.CommentId == null
                    || comments.Any(comment => comment.Id == row.CommentId)
                    || comments.Any(reply => reply.ParentCommentId == row.CommentId)));
    }

    internal async Task<NotificationView?> ProjectAsync(Guid notificationId, Guid recipientId, CancellationToken ct)
    {
        var row = await EligibleQuery(recipientId).Where(item => item.Id == notificationId)
            .Select(item => new
            {
                item.Id,
                item.Kind,
                item.ActorId,
                Username = item.Actor != null ? item.Actor.UserName : null,
                DisplayName = item.Actor != null ? item.Actor.DisplayName : null,
                Avatar = item.ActorId == null ? null : db.UserProfiles
                    .Where(profile => profile.UserId == item.ActorId
                        && profile.AvatarAsset != null
                        && profile.AvatarAsset.ProcessingStatus == MediaProcessingStatus.Finalized)
                    .Select(profile => profile.AvatarAssetId)
                    .FirstOrDefault(),
                item.PostId,
                item.CommentId,
                item.MessageId,
                item.IsRead,
                item.CreatedAtUtc
            }).SingleOrDefaultAsync(ct);
        if (row is null) return null;
        NotificationActorView? actor = null;
        if (row.ActorId is Guid actorId && row.Username is not null)
            actor = new NotificationActorView(
                actorId,
                row.Username,
                row.DisplayName ?? "",
                row.Avatar is Guid avatar ? $"/api/media/{avatar:D}" : null);
        return new NotificationView(
            row.Id,
            NotificationKinds.Name(row.Kind),
            actor,
            row.PostId,
            row.CommentId,
            row.IsRead,
            row.CreatedAtUtc,
            row.MessageId);
    }
}
