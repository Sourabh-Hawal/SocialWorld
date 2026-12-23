using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SocialWorld.Api.Follows;
using SocialWorld.Api.Posts;
using SocialWorld.Infrastructure.Media;
using SocialWorld.Infrastructure.Persistence;
using SocialWorld.Infrastructure.Persistence.Posts;
using SocialWorld.Infrastructure.Persistence.Profiles;
using SocialWorld.Infrastructure.Persistence.Reels;
using SocialWorld.Application.Media;
using SocialWorld.Api.Profiles;

namespace SocialWorld.Api.Reels;

public sealed class ReelService(
    SocialWorldDbContext db,
    IMediaFileStore store,
    IOptions<MediaStorageOptions> mediaOptions,
    TimeProvider clock,
    ILogger<ReelService> logger)
{
    public async Task<ReelCommandResult> CreateAsync(Guid userId, ReadOnlyMemory<byte> content,
        string? suppliedContentType, string? caption, string? location, CancellationToken ct)
    {
        if (!await IsActiveAsync(userId, ct)) return new ReelCommandResult.Unavailable();
        if (content.Length == 0) return new ReelCommandResult.CorruptMedia();
        if (content.Length > mediaOptions.Value.MaxReelBytes) return new ReelCommandResult.TooLarge();
        var inspected = ReelMediaInspector.Inspect(content.Span, suppliedContentType, mediaOptions.Value.MaxReelDurationSeconds);
        if (inspected is null)
        {
            // Separate size from format/duration failures for a stable HTTP contract.
            return content.Length > mediaOptions.Value.MaxReelBytes
                ? new ReelCommandResult.TooLarge()
                : ReelMediaInspector.HasApprovedContainer(content.Span)
                    ? new ReelCommandResult.InvalidDuration()
                    : new ReelCommandResult.UnsupportedMedia();
        }
        if (!PostFieldRules.TryNormalize(caption, location, null, null, out var fields, out var errors))
            return new ReelCommandResult.Invalid(errors);

        var postId = Guid.NewGuid();
        var assetId = Guid.NewGuid();
        var key = $"posts/{userId:N}/{assetId:N}";
        await store.StageAsync(key, inspected.Bytes, ct);
        var now = clock.GetUtcNow().UtcDateTime;
        var committed = false;
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            db.Posts.Add(new Post { Id = postId, UserId = userId, Kind = PostKind.Reel,
                Caption = fields.Caption, Location = fields.Location, CreatedAtUtc = now, UpdatedAtUtc = now });
            db.MediaAssets.Add(new MediaAsset { Id = assetId, OwnerUserId = userId, StorageKey = key,
                ContentType = inspected.ContentType, ByteLength = inspected.Bytes.Length,
                DurationSeconds = inspected.DurationSeconds, ProcessingStatus = MediaProcessingStatus.Staged, CreatedAtUtc = now });
            db.PostMedia.Add(new PostMedia { Id = Guid.NewGuid(), PostId = postId, AssetId = assetId,
                Position = 0, CreatedAtUtc = now });
            await db.SaveChangesAsync(ct);
            await store.FinalizeAsync(key, ct);
            var asset = await db.MediaAssets.SingleAsync(item => item.Id == assetId, ct);
            asset.ProcessingStatus = MediaProcessingStatus.Finalized;
            await db.SaveChangesAsync(ct);
            var result = (await PostProjection.ReadAsync(db, db.Posts.AsNoTracking().Where(item => item.Id == postId), userId, ct)).SingleOrDefault()
                ?? throw new InvalidOperationException("The created reel could not be projected.");
            await transaction.CommitAsync(ct);
            committed = true;
            return new ReelCommandResult.Created(result);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Reel persistence failed; commit completed {CommitCompleted}", committed);
            if (!committed)
            {
                try { await transaction.RollbackAsync(ct); } catch { }
                try { await store.DeleteAsync(key, ct); } catch { }
            }
            throw;
        }
    }

    public async Task<ReelPage?> ListAsync(Guid viewerId, FollowCursor? cursor, int take, CancellationToken ct)
    {
        if (!await IsActiveAsync(viewerId, ct)) return null;
        var query = db.VisiblePosts(viewerId, false).Where(post => post.Kind == PostKind.Reel);
        if (cursor is { } position)
            query = query.Where(post => post.CreatedAtUtc < position.CreatedAtUtc
                || (post.CreatedAtUtc == position.CreatedAtUtc && post.Id.CompareTo(position.Id) < 0));
        var ids = await query.OrderByDescending(item => item.CreatedAtUtc).ThenByDescending(item => item.Id)
            .Take(take + 1).Select(item => new { item.Id, item.CreatedAtUtc }).ToListAsync(ct);
        var more = ids.Count > take;
        if (more) ids.RemoveAt(ids.Count - 1);
        var items = new List<PostView>(ids.Count);
        foreach (var id in ids)
        {
            var view = (await PostProjection.ReadAsync(db, db.Posts.AsNoTracking().Where(item => item.Id == id.Id), viewerId, ct)).SingleOrDefault();
            if (view is not null) items.Add(view);
        }
        var next = more && items.Count > 0 ? new FollowCursor(items[^1].CreatedAtUtc, items[^1].Id).Encode() : null;
        return new ReelPage(items, next, more);
    }

    public async Task<PostView?> ReadAsync(Guid id, Guid viewerId, CancellationToken ct)
    {
        var post = await db.Posts.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id && item.Kind == PostKind.Reel, ct);
        return post is not null && await db.CanViewPostAsync(post, viewerId, ct)
            ? (await PostProjection.ReadAsync(db, db.Posts.AsNoTracking().Where(item => item.Id == id), viewerId, ct)).SingleOrDefault()
            : null;
    }

    public async Task<ReelCommandResult> RecordViewAsync(Guid id, Guid viewerId, CancellationToken ct)
    {
        if (!await IsActiveAsync(viewerId, ct)) return new ReelCommandResult.Unavailable();
        var post = await db.Posts.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id && item.Kind == PostKind.Reel, ct);
        if (post is null || !await db.CanViewPostAsync(post, viewerId, ct)) return new ReelCommandResult.NotFound();
        if (post.UserId == viewerId) return new ReelCommandResult.Recorded();
        var now = clock.GetUtcNow().UtcDateTime;
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE dbo.ReelViews SET ViewedAtUtc = {now}
            WHERE PostId = {id} AND ViewerId = {viewerId};
            IF @@ROWCOUNT = 0
            INSERT dbo.ReelViews(PostId, ViewerId, ViewedAtUtc)
            SELECT {id}, {viewerId}, {now}
            WHERE NOT EXISTS (SELECT 1 FROM dbo.ReelViews WITH (UPDLOCK,HOLDLOCK)
                WHERE PostId = {id} AND ViewerId = {viewerId});
            """, ct);
        await tx.CommitAsync(ct);
        return new ReelCommandResult.Recorded();
    }

    public async Task<AvatarFile?> OpenMediaAsync(Guid assetId, Guid viewerId, CancellationToken ct)
    {
        var row = await db.PostMedia.AsNoTracking().Where(item => item.AssetId == assetId
                && item.Post.Kind == PostKind.Reel && item.Asset.ProcessingStatus == MediaProcessingStatus.Finalized)
            .Select(item => new { item.Post, item.Asset.StorageKey, item.Asset.ContentType }).SingleOrDefaultAsync(ct);
        if (row is null || !await db.CanViewPostAsync(row.Post, viewerId, ct)) return null;
        var stream = await store.OpenReadAsync(row.StorageKey, ct);
        return stream is null ? null : new AvatarFile(stream, row.ContentType);
    }

    private Task<bool> IsActiveAsync(Guid id, CancellationToken ct) => db.Users.AnyAsync(user => user.Id == id && !user.IsSuspended && user.UserName != null, ct);
}
