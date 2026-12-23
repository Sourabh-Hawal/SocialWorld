using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SocialWorld.Api.Follows;
using SocialWorld.Api.Privacy;
using SocialWorld.Api.Profiles;
using SocialWorld.Application.Media;
using SocialWorld.Infrastructure.Media;
using SocialWorld.Infrastructure.Persistence;
using SocialWorld.Infrastructure.Persistence.Profiles;
using SocialWorld.Infrastructure.Persistence.Stories;

namespace SocialWorld.Api.Stories;

/// <summary>
/// Story persistence and access policy. Story rows are retained as tombstones after delete or expiry,
/// while every read requires an unexpired row and an active viewer. Media files are removed only after
/// the SQL transaction commits.
/// </summary>
public sealed class StoryService(
    SocialWorldDbContext db,
    IMediaFileStore store,
    IOptions<MediaStorageOptions> mediaOptions,
    TimeProvider clock,
    StoryPaging paging,
    ILogger<StoryService> logger)
{
    public async Task<StoryCommandResult> UploadAsync(
        Guid userId,
        ReadOnlyMemory<byte> content,
        string? suppliedContentType,
        CancellationToken ct)
    {
        if (!await IsActiveAsync(userId, ct))
            return new StoryCommandResult.Unavailable();
        if (content.Length == 0)
            return new StoryCommandResult.CorruptMedia();
        if (content.Length > mediaOptions.Value.MaxStoryBytes)
            return new StoryCommandResult.TooLarge();

        var prepared = Inspect(content.Span, suppliedContentType);
        if (prepared is null)
            return new StoryCommandResult.UnsupportedMedia();
        if (prepared.Value.Rejection is AvatarRejection.Corrupt)
            return new StoryCommandResult.CorruptMedia();
        if (prepared.Value.Rejection is AvatarRejection.Dimensions)
            return new StoryCommandResult.RejectedDimensions();
        var media = prepared.Value.Media;
        if (media.Bytes.Length > mediaOptions.Value.MaxStoryBytes)
            return new StoryCommandResult.TooLarge();

        var storyId = Guid.NewGuid();
        var assetId = Guid.NewGuid();
        var key = $"stories/{userId:N}/{assetId:N}";
        await store.StageAsync(key, media.Bytes, ct);
        var now = clock.GetUtcNow().UtcDateTime;
        var committed = false;
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var story = new Story
            {
                Id = storyId,
                UserId = userId,
                CreatedAtUtc = now,
                ExpiresAtUtc = now.AddHours(24)
            };
            db.Stories.Add(story);
            db.MediaAssets.Add(new MediaAsset
            {
                Id = assetId,
                OwnerUserId = userId,
                StorageKey = key,
                ContentType = media.ContentType,
                ByteLength = media.Bytes.Length,
                Width = media.Width,
                Height = media.Height,
                DurationSeconds = media.DurationSeconds,
                ProcessingStatus = MediaProcessingStatus.Staged,
                CreatedAtUtc = now
            });
            db.StoryMedia.Add(new StoryMedia
            {
                Id = Guid.NewGuid(), StoryId = storyId, AssetId = assetId,
                Position = 0, CreatedAtUtc = now
            });
            await db.SaveChangesAsync(ct);
            await store.FinalizeAsync(key, ct);
            var persistedAsset = await db.MediaAssets.SingleAsync(item => item.Id == assetId, ct);
            persistedAsset.ProcessingStatus = MediaProcessingStatus.Finalized;
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            committed = true;
            db.ChangeTracker.Clear();
            return new StoryCommandResult.Created(
                await ProjectAsync(storyId, userId, ct)
                ?? throw new InvalidOperationException("The created story could not be projected."));
        }
        catch
        {
            if (!committed)
            {
                try { await transaction.RollbackAsync(ct); } catch { /* preserve original failure */ }
                try { await store.DeleteAsync(key, ct); } catch (Exception exception) { logger.LogWarning(exception, "Story upload cleanup failed."); }
            }
            throw;
        }
    }

    public async Task<FollowPage<StoryDto>?> ListAsync(
        Guid viewerId, FollowCursor? cursor, int take, CancellationToken ct)
    {
        if (!await IsActiveAsync(viewerId, ct))
            return null;
        var now = clock.GetUtcNow().UtcDateTime;
        var query = VisibleQuery(viewerId, now);
        if (cursor is { } position)
        {
            query = query.Where(story => story.CreatedAtUtc < position.CreatedAtUtc
                || story.CreatedAtUtc == position.CreatedAtUtc
                    && story.Id.CompareTo(position.Id) < 0);
        }
        var rows = await query.OrderByDescending(story => story.CreatedAtUtc)
            .ThenByDescending(story => story.Id)
            .Take(take + 1)
            .Select(story => story.Id)
            .ToListAsync(ct);
        var hasMore = rows.Count > take;
        if (hasMore) rows.RemoveAt(rows.Count - 1);
        var items = new List<StoryDto>(rows.Count);
        foreach (var id in rows)
        {
            var item = await ProjectAsync(id, viewerId, ct);
            if (item is not null) items.Add(item);
        }
        var next = hasMore && items.Count > 0
            ? paging.Encode("stories", new FollowCursor(items[^1].CreatedAtUtc, items[^1].Id), viewerId, take)
            : null;
        return new FollowPage<StoryDto>(items, next, hasMore);
    }

    public async Task<StoryDto?> ReadAsync(Guid storyId, Guid viewerId, CancellationToken ct)
    {
        if (!await CanViewAsync(storyId, viewerId, ct))
            return null;
        return await ProjectAsync(storyId, viewerId, ct);
    }

    public async Task<StoryCommandResult> DeleteAsync(Guid storyId, Guid ownerId, CancellationToken ct)
    {
        if (!await IsActiveAsync(ownerId, ct))
            return new StoryCommandResult.Unavailable();
        var story = await db.Stories.SingleOrDefaultAsync(item => item.Id == storyId && item.UserId == ownerId, ct);
        if (story is null || story.DeletedAtUtc is not null)
            return new StoryCommandResult.NotFound();

        var now = clock.GetUtcNow().UtcDateTime;
        var media = await db.StoryMedia.Where(item => item.StoryId == storyId)
            .Select(item => new { item.AssetId, item.Asset.StorageKey }).ToListAsync(ct);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            story.DeletedAtUtc = now;
            await db.StoryViews.Where(item => item.StoryId == storyId).ExecuteDeleteAsync(ct);
            await db.StoryMedia.Where(item => item.StoryId == storyId).ExecuteDeleteAsync(ct);
            if (media.Count > 0)
                await db.MediaAssets.Where(item => media.Select(value => value.AssetId).Contains(item.Id)).ExecuteDeleteAsync(ct);
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            foreach (var item in media)
                await DeleteQuietlyAsync(item.StorageKey, ct);
            return new StoryCommandResult.Removed();
        }
        catch
        {
            try { await transaction.RollbackAsync(ct); } catch { }
            throw;
        }
    }

    public async Task<StoryCommandResult> MarkViewedAsync(Guid storyId, Guid viewerId, CancellationToken ct)
    {
        if (!await IsActiveAsync(viewerId, ct))
            return new StoryCommandResult.Unavailable();
        if (!await CanViewAsync(storyId, viewerId, ct))
            return new StoryCommandResult.NotFound();
        var owner = await db.Stories.AsNoTracking().Where(item => item.Id == storyId)
            .Select(item => item.UserId).SingleAsync(ct);
        if (owner == viewerId)
            return new StoryCommandResult.Removed();

        var now = clock.GetUtcNow().UtcDateTime;
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE dbo.StoryViews SET ViewedAtUtc = {now}
            WHERE StoryId = {storyId} AND ViewerId = {viewerId};
            IF @@ROWCOUNT = 0
                INSERT dbo.StoryViews(StoryId, ViewerId, ViewedAtUtc)
                SELECT {storyId}, {viewerId}, {now}
                WHERE NOT EXISTS (SELECT 1 FROM dbo.StoryViews WITH (UPDLOCK, HOLDLOCK)
                                  WHERE StoryId = {storyId} AND ViewerId = {viewerId});
            """, ct);
        await transaction.CommitAsync(ct);
        return new StoryCommandResult.Removed();
    }

    public async Task<FollowPage<StoryViewerDto>?> ListViewersAsync(
        Guid storyId, Guid ownerId, FollowCursor? cursor, int take, CancellationToken ct)
    {
        if (!await IsActiveAsync(ownerId, ct)) return null;
        var now = clock.GetUtcNow().UtcDateTime;
        var storyOwner = await db.Stories.AsNoTracking()
            .Where(item => item.Id == storyId && item.UserId == ownerId
                && item.DeletedAtUtc == null && item.ExpiresAtUtc > now)
            .AnyAsync(ct);
        if (!storyOwner) return null;
        var query = db.StoryViews.AsNoTracking()
            .Where(view => view.StoryId == storyId && !view.Viewer.IsSuspended && view.Viewer.UserName != null
                && !db.UserBlocks.Any(block =>
                    (block.BlockerId == ownerId && block.BlockedId == view.ViewerId)
                    || (block.BlockerId == view.ViewerId && block.BlockedId == ownerId)));
        if (cursor is { } position)
            query = query.Where(view => view.ViewedAtUtc < position.CreatedAtUtc
                || view.ViewedAtUtc == position.CreatedAtUtc && view.ViewerId.CompareTo(position.Id) < 0);
        var rows = await query.OrderByDescending(view => view.ViewedAtUtc).ThenByDescending(view => view.ViewerId)
            .Take(take + 1)
            .Select(view => new StoryViewerDto(view.ViewerId, view.Viewer.UserName!, view.Viewer.DisplayName, view.ViewedAtUtc))
            .ToListAsync(ct);
        var more = rows.Count > take;
        if (more) rows.RemoveAt(rows.Count - 1);
        var next = more && rows.Count > 0
            ? paging.Encode($"viewers:{storyId:D}", new FollowCursor(rows[^1].ViewedAtUtc, rows[^1].UserId), ownerId, take)
            : null;
        return new FollowPage<StoryViewerDto>(rows, next, more);
    }

    /// <summary>Marks expired rows and removes their references and local files. Reads never depend on this sweep.</summary>
    public async Task<int> CleanupExpiredAsync(CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var expired = await db.Stories.Where(item => item.DeletedAtUtc == null && item.ExpiresAtUtc <= now)
            .Select(item => item.Id).Take(100).ToListAsync(ct);
        var removed = 0;
        foreach (var storyId in expired)
        {
            var owner = await db.Stories.Where(item => item.Id == storyId).Select(item => item.UserId).SingleOrDefaultAsync(ct);
            if (owner == Guid.Empty) continue;
            var result = await DeleteExpiredAsync(storyId, owner, now, ct);
            if (result is not null) removed++;
        }
        return removed;
    }

    public async Task<AvatarFile?> OpenMediaAsync(Guid assetId, Guid viewerId, CancellationToken ct)
    {
        var row = await db.StoryMedia.AsNoTracking()
            .Where(item => item.AssetId == assetId && item.Asset.ProcessingStatus == MediaProcessingStatus.Finalized)
            .Select(item => new { item.StoryId, item.Asset.StorageKey, item.Asset.ContentType })
            .SingleOrDefaultAsync(ct);
        if (row is null || !await CanViewAsync(row.StoryId, viewerId, ct)) return null;
        var stream = await store.OpenReadAsync(row.StorageKey, ct);
        return stream is null ? null : new AvatarFile(stream, row.ContentType);
    }

    private IQueryable<Story> VisibleQuery(Guid viewerId, DateTime now) => db.Stories.AsNoTracking()
        .Where(story => story.DeletedAtUtc == null && story.ExpiresAtUtc > now && !story.User.IsSuspended
            && (story.UserId == viewerId
                || (!db.UserBlocks.Any(block =>
                    (block.BlockerId == viewerId && block.BlockedId == story.UserId)
                    || (block.BlockerId == story.UserId && block.BlockedId == viewerId))
                    && (!db.UserSettings.Any(settings => settings.UserId == story.UserId && settings.IsPrivate)
                        || db.UserFollows.Any(follow => follow.FollowerId == viewerId && follow.FollowedId == story.UserId)))));

    private async Task<bool> CanViewAsync(Guid storyId, Guid viewerId, CancellationToken ct)
    {
        if (!await IsActiveAsync(viewerId, ct)) return false;
        var story = await db.Stories.AsNoTracking().Where(item => item.Id == storyId)
            .Select(item => new { item.UserId, item.DeletedAtUtc, item.ExpiresAtUtc, OwnerSuspended = item.User.IsSuspended })
            .SingleOrDefaultAsync(ct);
        if (story is null || story.DeletedAtUtc is not null || story.ExpiresAtUtc <= clock.GetUtcNow().UtcDateTime || story.OwnerSuspended)
            return false;
        if (story.UserId == viewerId) return true;
        if (await db.UserBlocks.Between(viewerId, story.UserId).AnyAsync(ct)) return false;
        if (!await db.UserSettings.AnyAsync(item => item.UserId == story.UserId && item.IsPrivate, ct)) return true;
        return await db.UserFollows.AnyAsync(item => item.FollowerId == viewerId && item.FollowedId == story.UserId, ct);
    }

    private async Task<StoryDto?> ProjectAsync(Guid storyId, Guid viewerId, CancellationToken ct)
    {
        var row = await db.Stories.AsNoTracking().Where(item => item.Id == storyId && item.DeletedAtUtc == null)
            .Select(item => new
            {
                item.Id, item.UserId, Username = item.User.UserName!, item.User.DisplayName,
                item.CreatedAtUtc, item.ExpiresAtUtc,
                ViewerCount = item.Views.Count(view => !view.Viewer.IsSuspended
                    && !db.UserBlocks.Any(block =>
                        (block.BlockerId == item.UserId && block.BlockedId == view.ViewerId)
                        || (block.BlockerId == view.ViewerId && block.BlockedId == item.UserId))),
                HasViewed = item.Views.Any(view => view.ViewerId == viewerId)
            }).SingleOrDefaultAsync(ct);
        if (row is null) return null;
        var media = await db.StoryMedia.AsNoTracking().Where(item => item.StoryId == storyId
                && item.Asset.ProcessingStatus == MediaProcessingStatus.Finalized)
            .OrderBy(item => item.Position)
            .Select(item => new StoryMediaDto(item.AssetId,
                item.Asset.ContentType.StartsWith("video/", StringComparison.OrdinalIgnoreCase) ? "video" : "image",
                $"/api/media/{item.AssetId:D}", item.Asset.ContentType, item.Asset.ByteLength,
                item.Asset.Width, item.Asset.Height, item.Asset.DurationSeconds))
            .ToListAsync(ct);
        return new StoryDto(row.Id, row.UserId, row.Username, row.DisplayName, row.CreatedAtUtc,
            row.ExpiresAtUtc, media, row.ViewerCount, row.HasViewed);
    }

    private async Task<Story?> DeleteExpiredAsync(Guid storyId, Guid ownerId, DateTime now, CancellationToken ct)
    {
        var story = await db.Stories.SingleOrDefaultAsync(item => item.Id == storyId && item.UserId == ownerId
            && item.DeletedAtUtc == null && item.ExpiresAtUtc <= now, ct);
        if (story is null) return null;
        var media = await db.StoryMedia.Where(item => item.StoryId == storyId)
            .Select(item => new { item.AssetId, item.Asset.StorageKey }).ToListAsync(ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        story.DeletedAtUtc = now;
        await db.StoryViews.Where(item => item.StoryId == storyId).ExecuteDeleteAsync(ct);
        await db.StoryMedia.Where(item => item.StoryId == storyId).ExecuteDeleteAsync(ct);
        if (media.Count > 0)
            await db.MediaAssets.Where(item => media.Select(item => item.AssetId).Contains(item.Id)).ExecuteDeleteAsync(ct);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        foreach (var item in media) await DeleteQuietlyAsync(item.StorageKey, ct);
        return story;
    }

    private Task<bool> IsActiveAsync(Guid id, CancellationToken ct) =>
        db.Users.AnyAsync(user => user.Id == id && !user.IsSuspended && user.UserName != null, ct);

    private async Task DeleteQuietlyAsync(string key, CancellationToken ct)
    {
        try { await store.DeleteAsync(key, ct); } catch (Exception exception) { logger.LogWarning(exception, "Story media cleanup failed."); }
    }

    private static PreparedMedia? Inspect(ReadOnlySpan<byte> content, string? suppliedContentType)
    {
        try
        {
            var image = AvatarImageSanitizer.Inspect(content);
            return new PreparedMedia(image.Bytes, image.ContentType, image.Width, image.Height, null, null);
        }
        catch (AvatarImageRejectedException exception) when (exception.Reason is AvatarRejection.Dimensions or AvatarRejection.Corrupt)
        {
            return new PreparedMedia([], "", null, null, null, exception.Reason);
        }
        catch (AvatarImageRejectedException exception) when (exception.Reason is AvatarRejection.Unsupported)
        {
            // A declared image type with an invalid signature is a corrupt upload;
            // an unrelated declared type remains an unsupported media type.
            if (IsDeclaredStoryMediaType(suppliedContentType))
                return new PreparedMedia([], "", null, null, null, AvatarRejection.Corrupt);
        }

        if (LooksLikeMp4(content))
            return new PreparedMedia(content.ToArray(), "video/mp4", null, null, null, null);
        if (LooksLikeWebm(content))
            return new PreparedMedia(content.ToArray(), "video/webm", null, null, null, null);
        return IsDeclaredStoryMediaType(suppliedContentType)
            ? new PreparedMedia([], "", null, null, null, AvatarRejection.Corrupt)
            : null;
    }

    private static bool IsDeclaredStoryMediaType(string? contentType) =>
        contentType?.StartsWith("image/", StringComparison.OrdinalIgnoreCase) == true
        || contentType?.StartsWith("video/", StringComparison.OrdinalIgnoreCase) == true;

    private static bool LooksLikeMp4(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length < 16) return false;
        var size = System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(bytes[..4]);
        if (size is < 16 or > 1024 * 1024 || bytes[4..8].SequenceEqual("ftyp"u8) is false) return false;
        var brand = bytes[8..12];
        return brand.SequenceEqual("isom"u8) || brand.SequenceEqual("iso2"u8)
            || brand.SequenceEqual("mp41"u8) || brand.SequenceEqual("mp42"u8)
            || brand.SequenceEqual("avc1"u8) || brand.SequenceEqual("M4V "u8);
    }

    private static bool LooksLikeWebm(ReadOnlySpan<byte> bytes) => bytes.Length >= 4 && bytes[..4].SequenceEqual(new byte[] { 0x1A, 0x45, 0xDF, 0xA3 });

    private readonly record struct PreparedMedia(
        byte[] Bytes, string ContentType, int? Width, int? Height, decimal? DurationSeconds, AvatarRejection? Rejection)
    {
        public MediaAssetProjection Media => new(Bytes, ContentType, Width, Height, DurationSeconds);
    }

    private sealed record MediaAssetProjection(byte[] Bytes, string ContentType, int? Width, int? Height, decimal? DurationSeconds);
}

