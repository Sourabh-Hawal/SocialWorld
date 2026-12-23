using Microsoft.EntityFrameworkCore;
using SocialWorld.Api.Follows;
using SocialWorld.Infrastructure.Persistence;
using SocialWorld.Infrastructure.Persistence.Notifications;
using SocialWorld.Infrastructure.Persistence.Profiles;

namespace SocialWorld.Api.Notifications;

public sealed class NotificationService(
    SocialWorldDbContext db,
    NotificationPaging paging,
    NotificationWriter writer)
{
    public async Task<FollowPage<NotificationView>?> ListAsync(
        Guid recipient, FollowCursor? cursor, int take, CancellationToken ct)
    {
        if (!await ActiveAsync(recipient, ct)) return null;
        var query = writer.EligibleQuery(recipient);
        if (cursor is { } position)
            query = query.Where(row =>
                row.CreatedAtUtc < position.CreatedAtUtc
                || (row.CreatedAtUtc == position.CreatedAtUtc && row.Id.CompareTo(position.Id) < 0));

        var rows = await query
            .OrderByDescending(row => row.CreatedAtUtc)
            .ThenByDescending(row => row.Id)
            .Take(take + 1)
            .Select(row => new
            {
                row.Id,
                row.Kind,
                row.ActorId,
                Username = row.Actor != null ? row.Actor.UserName : null,
                DisplayName = row.Actor != null ? row.Actor.DisplayName : null,
                Avatar = row.ActorId == null ? null : db.UserProfiles
                    .Where(profile => profile.UserId == row.ActorId
                        && profile.AvatarAsset != null
                        && profile.AvatarAsset.ProcessingStatus == MediaProcessingStatus.Finalized)
                    .Select(profile => profile.AvatarAssetId)
                    .FirstOrDefault(),
                row.PostId,
                row.CommentId,
                row.MessageId,
                row.IsRead,
                row.CreatedAtUtc
            }).ToListAsync(ct);

        var more = rows.Count > take;
        if (more) rows.RemoveAt(rows.Count - 1);
        var items = rows.Select(row =>
        {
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
        }).ToArray();
        var next = more && items.Length > 0
            ? paging.Encode(new FollowCursor(items[^1].CreatedAtUtc, items[^1].Id), recipient, take)
            : null;
        return new FollowPage<NotificationView>(items, next, more);
    }

    public async Task<UnreadCountView?> UnreadCountAsync(Guid recipient, CancellationToken ct)
    {
        if (!await ActiveAsync(recipient, ct)) return null;
        var count = await writer.EligibleUnreadQuery(recipient).CountAsync(ct);
        return new UnreadCountView(count);
    }

    public async Task<bool?> MarkReadAsync(Guid recipient, Guid notificationId, CancellationToken ct)
    {
        if (!await ActiveAsync(recipient, ct)) return null;
        if (!await writer.EligibleQuery(recipient).AnyAsync(row => row.Id == notificationId, ct))
            return false;
        await db.Notifications
            .Where(row => row.Id == notificationId && row.RecipientId == recipient && !row.IsRead)
            .ExecuteUpdateAsync(setters => setters.SetProperty(row => row.IsRead, true), ct);
        await writer.PublishUnreadAsync(recipient, ct);
        return true;
    }

    public async Task<bool> MarkAllReadAsync(Guid recipient, CancellationToken ct)
    {
        if (!await ActiveAsync(recipient, ct)) return false;
        var ids = await writer.EligibleUnreadQuery(recipient).Select(row => row.Id).ToArrayAsync(ct);
        if (ids.Length > 0)
            await db.Notifications.Where(row => ids.Contains(row.Id))
                .ExecuteUpdateAsync(setters => setters.SetProperty(row => row.IsRead, true), ct);
        await writer.PublishUnreadAsync(recipient, ct);
        return true;
    }

    private Task<bool> ActiveAsync(Guid recipient, CancellationToken ct) =>
        db.Users.AnyAsync(user => user.Id == recipient && !user.IsSuspended, ct);
}
