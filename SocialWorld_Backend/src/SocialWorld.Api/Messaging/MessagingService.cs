using System.Data;
using System.Security.Cryptography;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using SocialWorld.Api.Follows;
using SocialWorld.Api.Notifications;
using SocialWorld.Infrastructure.Persistence;
using SocialWorld.Infrastructure.Persistence.Messaging;
using SocialWorld.Infrastructure.Persistence.Notifications;

namespace SocialWorld.Api.Messaging;

public sealed class MessagingService(
    SocialWorldDbContext db,
    TimeProvider clock,
    MessagingPaging paging,
    NotificationWriter notifications,
    IHubContext<MessagesHub> messagesHub)
{
    public async Task<MessagingResult<ConversationView>> CreateDirectAsync(
        Guid callerId, Guid targetId, CancellationToken ct)
    {
        if (callerId == targetId) return new(MessagingStatus.Self);
        if (!await ActiveAsync(callerId, ct)) return new(MessagingStatus.Unavailable);
        if (!await ActiveAsync(targetId, ct)) return new(MessagingStatus.NotFound);
        if (await IsBlockedAsync(callerId, targetId, ct)) return new(MessagingStatus.NotFound);

        var key = PairKey(callerId, targetId);
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        try
        {
            // Recheck under the serializable transaction so a concurrent block cannot
            // turn an otherwise valid request into a persisted private relationship.
            if (await IsBlockedAsync(callerId, targetId, ct)
                || !await ActiveAsync(callerId, ct) || !await ActiveAsync(targetId, ct))
            {
                await transaction.RollbackAsync(ct);
                return new(MessagingStatus.NotFound);
            }
            var existing = await db.Conversations
                .SingleOrDefaultAsync(row => row.DirectPairKey == key, ct);
            if (existing is null)
            {
                var now = clock.GetUtcNow().UtcDateTime;
                existing = new Conversation
                {
                    Id = Guid.NewGuid(), Kind = ConversationKinds.Direct, DirectPairKey = key,
                    CreatedAtUtc = now, UpdatedAtUtc = now
                };
                db.Conversations.Add(existing);
                db.ConversationMembers.AddRange(
                    new ConversationMember { ConversationId = existing.Id, UserId = callerId, JoinedAtUtc = now },
                    new ConversationMember { ConversationId = existing.Id, UserId = targetId, JoinedAtUtc = now });
                await db.SaveChangesAsync(ct);
            }
            await transaction.CommitAsync(ct);
            return new(MessagingStatus.Ok, await ProjectConversationAsync(existing.Id, callerId, ct));
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync(ct);
            db.ChangeTracker.Clear();
            var existing = await db.Conversations.SingleOrDefaultAsync(row => row.DirectPairKey == key, ct);
            return existing is null
                ? new(MessagingStatus.Conflict)
                : new(MessagingStatus.Ok, await ProjectConversationAsync(existing.Id, callerId, ct));
        }
    }

    public async Task<MessagingPage<ConversationView>?> ListAsync(
        Guid callerId, FollowCursor? cursor, int take, CancellationToken ct)
    {
        if (!await ActiveAsync(callerId, ct)) return null;
        var query = db.Conversations.AsNoTracking().Where(conversation =>
            conversation.Members.Any(member => member.UserId == callerId && member.LeftAtUtc == null)
            && conversation.Members.Where(member => member.UserId != callerId && member.LeftAtUtc == null)
                .All(member => !member.User.IsSuspended && member.User.UserName != null)
            && !db.UserBlocks.Any(block =>
                block.BlockerId == callerId && conversation.Members.Any(member => member.UserId == block.BlockedId)
                || block.BlockedId == callerId && conversation.Members.Any(member => member.UserId == block.BlockerId)));
        if (cursor is { } position)
            query = query.Where(conversation => conversation.UpdatedAtUtc < position.CreatedAtUtc
                || conversation.UpdatedAtUtc == position.CreatedAtUtc && conversation.Id.CompareTo(position.Id) < 0);

        var rows = await query.OrderByDescending(row => row.UpdatedAtUtc).ThenByDescending(row => row.Id)
            .Take(take + 1).Select(row => row.Id).ToListAsync(ct);
        var more = rows.Count > take;
        if (more) rows.RemoveAt(rows.Count - 1);
        var items = new List<ConversationView>(rows.Count);
        foreach (var id in rows)
            items.Add(await ProjectConversationAsync(id, callerId, ct));
        var next = more && items.Count > 0
            ? paging.Encode("conversations", new FollowCursor(items[^1].UpdatedAtUtc, items[^1].Id), callerId, take)
            : null;
        return new MessagingPage<ConversationView>(items, next, more);
    }

    public async Task<MessagingPage<MessageView>?> HistoryAsync(
        Guid callerId, Guid conversationId, FollowCursor? cursor, int take, CancellationToken ct)
    {
        if (!await CanAccessAsync(callerId, conversationId, ct)) return null;
        var query = db.Messages.AsNoTracking().Where(message => message.ConversationId == conversationId);
        if (cursor is { } position)
            query = query.Where(message => message.CreatedAtUtc < position.CreatedAtUtc
                || message.CreatedAtUtc == position.CreatedAtUtc && message.Id.CompareTo(position.Id) < 0);
        var rows = await query.OrderByDescending(row => row.CreatedAtUtc).ThenByDescending(row => row.Id)
            .Take(take + 1)
            .Select(row => new MessageRow(
                row.Id, row.ConversationId, row.SenderId, row.Sender.UserName!, row.Sender.DisplayName,
                row.ClientMessageId, row.Body, row.CreatedAtUtc, row.DeletedAtUtc,
                row.SenderId == callerId || row.ReadReceipts.Any(receipt => receipt.UserId == callerId)))
            .ToListAsync(ct);
        var more = rows.Count > take;
        if (more) rows.RemoveAt(rows.Count - 1);
        var items = rows.Select(row => ToMessageView(row)).ToList();
        var next = more && items.Count > 0
            ? paging.Encode($"messages:{conversationId:D}", new FollowCursor(items[^1].CreatedAtUtc, items[^1].Id), callerId, take)
            : null;
        return new MessagingPage<MessageView>(items, next, more);
    }

    public async Task<MessagingResult<MessageView>> SendAsync(
        Guid callerId, Guid conversationId, Guid clientMessageId, string body, CancellationToken ct)
    {
        if (!MessageRules.TryBody(body, out var normalized)) return new(MessagingStatus.Invalid);
        if (clientMessageId == Guid.Empty) return new(MessagingStatus.Invalid);
        if (!await ActiveAsync(callerId, ct)) return new(MessagingStatus.Unavailable);
        if (!await CanAccessAsync(callerId, conversationId, ct)) return new(MessagingStatus.NotFound);

        // The unique (conversation, sender, client id) index is the idempotency gate.
        // Read-committed keeps concurrent retries from holding serializable range locks
        // across the notification and conversation-update work.
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        try
        {
            if (!await CanAccessAsync(callerId, conversationId, ct))
            {
                await transaction.RollbackAsync(ct);
                return new(MessagingStatus.NotFound);
            }
            var duplicate = await db.Messages.AsNoTracking()
                .SingleOrDefaultAsync(message => message.ConversationId == conversationId
                    && message.SenderId == callerId && message.ClientMessageId == clientMessageId, ct);
            if (duplicate is not null)
            {
                await transaction.CommitAsync(ct);
                return new(MessagingStatus.Ok, await ProjectMessageAsync(duplicate.Id, callerId, ct));
            }

            var now = clock.GetUtcNow().UtcDateTime;
            var message = new Message
            {
                Id = Guid.NewGuid(), ConversationId = conversationId, SenderId = callerId,
                ClientMessageId = clientMessageId, Body = normalized, CreatedAtUtc = now
            };
            db.Messages.Add(message);
            await db.Conversations.Where(row => row.Id == conversationId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(row => row.UpdatedAtUtc, now), ct);
            var recipients = await db.ConversationMembers.AsNoTracking()
                .Where(member => member.ConversationId == conversationId && member.UserId != callerId && member.LeftAtUtc == null)
                .Select(member => member.UserId).ToArrayAsync(ct);
            foreach (var recipient in recipients)
                await notifications.AddAsync(recipient, callerId, NotificationKinds.Message, null, null, ct, message.Id);
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            var view = await ProjectMessageAsync(message.Id, callerId, ct);
            await notifications.FlushAsync(ct);
            foreach (var recipient in recipients)
                await PublishAsync(recipient, view, ct);
            await PublishAsync(callerId, view, ct);
            return new(MessagingStatus.Ok, view);
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync(ct);
            db.ChangeTracker.Clear();
            var duplicate = await db.Messages.AsNoTracking().SingleOrDefaultAsync(message =>
                message.ConversationId == conversationId && message.SenderId == callerId
                && message.ClientMessageId == clientMessageId, ct);
            return duplicate is null
                ? new(MessagingStatus.Conflict)
                : new(MessagingStatus.Ok, await ProjectMessageAsync(duplicate.Id, callerId, ct));
        }
    }

    public async Task<MessagingStatus> MarkReadAsync(Guid callerId, Guid messageId, CancellationToken ct)
    {
        if (!await ActiveAsync(callerId, ct)) return MessagingStatus.Unavailable;
        var conversationId = await db.Messages.AsNoTracking().Where(message => message.Id == messageId)
            .Select(message => (Guid?)message.ConversationId).SingleOrDefaultAsync(ct);
        if (conversationId is not Guid conversation || !await CanAccessAsync(callerId, conversation, ct))
            return MessagingStatus.NotFound;
        var now = clock.GetUtcNow().UtcDateTime;
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE dbo.MessageReadReceipts SET ReadAtUtc = {now}
            WHERE MessageId = {messageId} AND UserId = {callerId};
            IF @@ROWCOUNT = 0
                INSERT dbo.MessageReadReceipts(MessageId, UserId, ReadAtUtc)
                SELECT {messageId}, {callerId}, {now}
                WHERE NOT EXISTS (SELECT 1 FROM dbo.MessageReadReceipts WITH (UPDLOCK, HOLDLOCK)
                                  WHERE MessageId = {messageId} AND UserId = {callerId});
            """, ct);
        await tx.CommitAsync(ct);
        return MessagingStatus.Ok;
    }

    private async Task<ConversationView> ProjectConversationAsync(Guid id, Guid viewer, CancellationToken ct)
    {
        var row = await db.Conversations.AsNoTracking().Where(conversation => conversation.Id == id)
            .Select(conversation => new
            {
                conversation.Id, conversation.Kind, conversation.CreatedAtUtc, conversation.UpdatedAtUtc,
                Other = conversation.Members.Where(member => member.UserId != viewer && member.LeftAtUtc == null)
                    .Select(member => new { member.UserId, Username = member.User.UserName!, member.User.DisplayName }).FirstOrDefault(),
                Last = conversation.Messages.OrderByDescending(message => message.CreatedAtUtc).ThenByDescending(message => message.Id)
                    .Select(message => new MessageRow(
                        message.Id, message.ConversationId, message.SenderId, message.Sender.UserName!,
                        message.Sender.DisplayName, message.ClientMessageId, message.Body, message.CreatedAtUtc,
                        message.DeletedAtUtc,
                        message.SenderId == viewer || message.ReadReceipts.Any(receipt => receipt.UserId == viewer)))
                    .FirstOrDefault(),
                Unread = conversation.Messages.Count(message => message.SenderId != viewer
                    && !message.ReadReceipts.Any(receipt => receipt.UserId == viewer))
            }).SingleAsync(ct);
        var other = row.Other is null ? null : new MessageParticipantView(row.Other.UserId, row.Other.Username, row.Other.DisplayName);
        return new ConversationView(row.Id, row.Kind, other, row.Last is null ? null : ToMessageView(row.Last), row.Unread, row.CreatedAtUtc, row.UpdatedAtUtc);
    }

    private async Task<MessageView> ProjectMessageAsync(Guid id, Guid viewer, CancellationToken ct)
    {
        var row = await db.Messages.AsNoTracking().Where(message => message.Id == id)
            .Select(message => new MessageRow(
                message.Id, message.ConversationId, message.SenderId, message.Sender.UserName!,
                message.Sender.DisplayName, message.ClientMessageId, message.Body, message.CreatedAtUtc,
                message.DeletedAtUtc,
                message.SenderId == viewer || message.ReadReceipts.Any(receipt => receipt.UserId == viewer)))
            .SingleAsync(ct);
        return ToMessageView(row);
    }

    private async Task<bool> CanAccessAsync(Guid caller, Guid conversationId, CancellationToken ct)
    {
        var members = await db.ConversationMembers.AsNoTracking()
            .Where(member => member.ConversationId == conversationId && member.LeftAtUtc == null)
            .Select(member => member.UserId).ToArrayAsync(ct);
        if (members.Length < 2 || !members.Contains(caller)) return false;
        if (await db.Users.AnyAsync(user => members.Contains(user.Id)
            && (user.IsSuspended || user.UserName == null), ct)) return false;
        return !await db.UserBlocks.AnyAsync(block => members.Contains(block.BlockerId)
            && members.Contains(block.BlockedId) && block.BlockerId != block.BlockedId, ct);
    }

    private Task<bool> ActiveAsync(Guid id, CancellationToken ct) =>
        db.Users.AnyAsync(user => user.Id == id && !user.IsSuspended && user.UserName != null, ct);

    private Task<bool> IsBlockedAsync(Guid first, Guid second, CancellationToken ct) =>
        db.UserBlocks.AnyAsync(block => (block.BlockerId == first && block.BlockedId == second)
            || (block.BlockerId == second && block.BlockedId == first), ct);

    private static byte[] PairKey(Guid first, Guid second)
    {
        var low = first.CompareTo(second) < 0 ? first : second;
        var high = first.CompareTo(second) < 0 ? second : first;
        Span<byte> bytes = stackalloc byte[32];
        low.TryWriteBytes(bytes[..16]);
        high.TryWriteBytes(bytes[16..]);
        return SHA256.HashData(bytes);
    }

    private static MessageView ToMessageView(MessageRow row) => new(
        row.Id, row.ConversationId, row.SenderId, row.SenderUsername, row.SenderDisplayName,
        row.ClientMessageId, row.DeletedAtUtc is null ? row.Body : "[deleted]", row.CreatedAtUtc, row.IsRead, row.DeletedAtUtc);

    private sealed record MessageRow(
        Guid Id,
        Guid ConversationId,
        Guid SenderId,
        string SenderUsername,
        string SenderDisplayName,
        Guid ClientMessageId,
        string Body,
        DateTime CreatedAtUtc,
        DateTime? DeletedAtUtc,
        bool IsRead);

    private async Task PublishAsync(Guid recipient, MessageView view, CancellationToken ct)
    {
        try { await messagesHub.Clients.Group(MessagesHub.Group(recipient)).SendAsync("message", view, ct); }
        catch { /* SQL is authoritative; reconnect reads history. */ }
    }
}
