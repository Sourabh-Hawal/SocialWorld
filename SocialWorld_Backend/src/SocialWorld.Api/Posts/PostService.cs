using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SocialWorld.Api.Follows;
using SocialWorld.Api.Notifications;
using SocialWorld.Api.Privacy;
using SocialWorld.Api.Profiles;
using SocialWorld.Application.Media;
using SocialWorld.Infrastructure.Media;
using SocialWorld.Infrastructure.Persistence;
using SocialWorld.Infrastructure.Persistence.Notifications;
using SocialWorld.Infrastructure.Persistence.Posts;
using SocialWorld.Infrastructure.Persistence.Profiles;

namespace SocialWorld.Api.Posts;

public sealed class PostService(
    SocialWorldDbContext db,
    IMediaFileStore store,
    IOptions<MediaStorageOptions> mediaOptions,
    TimeProvider clock,
    ILogger<PostService> logger,
    NotificationWriter notifications)
{
    public async Task<PostCommandResult> CreateAsync(
        Guid userId,
        string? caption,
        string? location,
        IReadOnlyList<string>? hashtags,
        IReadOnlyList<Guid>? taggedUserIds,
        IReadOnlyList<(ReadOnlyMemory<byte> Bytes, string? AltText)> images,
        CancellationToken cancellationToken)
    {
        if (!await IsActiveAsync(userId, cancellationToken))
            return new PostCommandResult.Unavailable();
        if (!PostFieldRules.TryNormalize(caption, location, hashtags, taggedUserIds, out var fields, out var errors))
            return new PostCommandResult.Invalid(errors);
        if (images.Count is < 1 || images.Count > mediaOptions.Value.MaxImagesPerPost)
        {
            return new PostCommandResult.Invalid(new Dictionary<string, string[]>(StringComparer.Ordinal)
            {
                ["images"] = [$"Attach 1 to {mediaOptions.Value.MaxImagesPerPost} JPEG or PNG images."]
            });
        }

        var prepared = new List<(AvatarImage Image, string? AltText, Guid AssetId, string Key)>();
        for (var index = 0; index < images.Count; index++)
        {
            var (bytes, altText) = images[index];
            if (bytes.Length == 0)
                return new PostCommandResult.CorruptImage();
            if (bytes.Length > mediaOptions.Value.MaxPostImageBytes)
                return new PostCommandResult.TooLarge();
            if (altText is { Length: > 0 } && altText.Trim().Length > PostFieldRules.MaxAltTextLength)
            {
                return new PostCommandResult.Invalid(new Dictionary<string, string[]>(StringComparer.Ordinal)
                {
                    ["altText"] = [$"Alt text must be {PostFieldRules.MaxAltTextLength} characters or fewer."]
                });
            }

            AvatarImage image;
            try
            {
                image = AvatarImageSanitizer.Inspect(bytes.Span);
            }
            catch (AvatarImageRejectedException exception)
            {
                return exception.Reason switch
                {
                    AvatarRejection.Unsupported => new PostCommandResult.UnsupportedMedia(),
                    AvatarRejection.Dimensions => new PostCommandResult.RejectedDimensions(),
                    _ => new PostCommandResult.CorruptImage()
                };
            }

            if (image.Bytes.Length > mediaOptions.Value.MaxPostImageBytes)
                return new PostCommandResult.TooLarge();
            var assetId = Guid.NewGuid();
            prepared.Add((image, string.IsNullOrWhiteSpace(altText) ? null : altText.Trim(), assetId, $"posts/{userId:N}/{assetId:N}"));
        }

        var taggable = await FilterTaggableAsync(userId, fields.TaggedUserIds, cancellationToken);
        var now = clock.GetUtcNow().UtcDateTime;
        var postId = Guid.NewGuid();
        foreach (var item in prepared)
            await store.StageAsync(item.Key, item.Image.Bytes, cancellationToken);

        var committed = false;
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            db.Posts.Add(new Post
            {
                Id = postId,
                UserId = userId,
                Kind = PostKind.Image,
                Caption = fields.Caption,
                Location = fields.Location,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            });
            await db.SaveChangesAsync(cancellationToken);

            for (var position = 0; position < prepared.Count; position++)
            {
                var item = prepared[position];
                db.MediaAssets.Add(new MediaAsset
                {
                    Id = item.AssetId,
                    OwnerUserId = userId,
                    StorageKey = item.Key,
                    ContentType = item.Image.ContentType,
                    ByteLength = item.Image.Bytes.Length,
                    Width = item.Image.Width,
                    Height = item.Image.Height,
                    ProcessingStatus = MediaProcessingStatus.Staged,
                    CreatedAtUtc = now
                });
                db.PostMedia.Add(new PostMedia
                {
                    Id = Guid.NewGuid(),
                    PostId = postId,
                    AssetId = item.AssetId,
                    Position = position,
                    AltText = item.AltText,
                    CreatedAtUtc = now
                });
            }

            await db.SaveChangesAsync(cancellationToken);
            foreach (var item in prepared)
                await store.FinalizeAsync(item.Key, cancellationToken);

            foreach (var asset in db.MediaAssets.Local.Where(asset => prepared.Any(item => item.AssetId == asset.Id)))
                asset.ProcessingStatus = MediaProcessingStatus.Finalized;
            await AttachHashtagsAsync(postId, fields.Hashtags, now, cancellationToken);
            foreach (var tagged in taggable)
            {
                db.PostUserTags.Add(new PostUserTag
                {
                    PostId = postId,
                    TaggedUserId = tagged,
                    CreatedAtUtc = now
                });
            }

            await db.SaveChangesAsync(cancellationToken);
            foreach (var tagged in taggable)
                await notifications.AddAsync(tagged, userId, NotificationKinds.PostTag, postId, null, cancellationToken);
            // Prepare the response before committing. A failed projection must roll back the write
            // and clean up media, rather than return 500 after silently saving a successful upload.
            var created = await ReadOwnedAsync(postId, userId, cancellationToken)
                ?? throw new InvalidOperationException("The newly created post could not be projected.");
            await transaction.CommitAsync(cancellationToken);
            committed = true;
            await notifications.FlushAsync(cancellationToken);
            return new PostCommandResult.Created(created);
        }
        catch (Exception exception)
        {
            // SQL error numbers aid diagnosis without logging user text, command parameters or exception messages.
            if ((exception as SqlException ?? exception.InnerException as SqlException) is { } sql)
                logger.LogError("Post persistence failed; SQL error {SqlErrorNumber}; commit completed {CommitCompleted}", sql.Number, committed);
            if (!committed)
            {
                await TryRollbackAsync(transaction, cancellationToken);
                foreach (var item in prepared)
                    await DeleteQuietlyAsync(item.Key, cancellationToken);
            }

            throw;
        }
    }

    public async Task<PostView?> ReadAsync(Guid postId, Guid? viewerId, CancellationToken cancellationToken)
    {
        var post = await db.Posts.AsNoTracking().SingleOrDefaultAsync(item => item.Id == postId, cancellationToken);
        if (post is null || !await db.CanViewPostAsync(post, viewerId, cancellationToken))
            return null;
        return await ProjectAsync(postId, viewerId, cancellationToken);
    }

    public async Task<FollowPage<PostView>?> ListByUserAsync(
        Guid authorId, Guid? viewerId, FollowCursor? cursor, int take, CancellationToken cancellationToken)
    {
        var author = await db.Users.AsNoTracking()
            .Where(user => user.Id == authorId)
            .Select(user => new { user.IsSuspended })
            .SingleOrDefaultAsync(cancellationToken);
        if (author is null || author.IsSuspended)
            return null;
        if (viewerId is Guid viewer && await db.UserBlocks.Between(viewer, authorId).AnyAsync(cancellationToken))
            return null;
        if (viewerId != authorId)
        {
            var isPrivate = await db.UserSettings.AnyAsync(
                settings => settings.UserId == authorId && settings.IsPrivate, cancellationToken);
            if (isPrivate)
            {
                if (viewerId is not Guid follower
                    || !await db.UserFollows.AnyAsync(
                        follow => follow.FollowerId == follower && follow.FollowedId == authorId, cancellationToken))
                {
                    return null;
                }
            }
        }

        var query = db.VisiblePosts(viewerId, includeArchivedForOwner: true)
            .Where(post => post.UserId == authorId);
        if (viewerId != authorId)
            query = query.Where(post => post.ArchivedAtUtc == null);
        if (cursor is { } position)
        {
            query = query.Where(post => post.CreatedAtUtc < position.CreatedAtUtc
                || (post.CreatedAtUtc == position.CreatedAtUtc && post.Id.CompareTo(position.Id) < 0));
        }

        var ids = await query
            .OrderByDescending(post => post.CreatedAtUtc)
            .ThenByDescending(post => post.Id)
            .Take(take + 1)
            .Select(post => new { post.Id, post.CreatedAtUtc })
            .ToListAsync(cancellationToken);
        var pageIds = ids.Take(take).Select(item => item.Id).ToList();
        var views = new List<PostView>();
        foreach (var id in pageIds)
        {
            var view = await ProjectAsync(id, viewerId, cancellationToken);
            if (view is not null)
                views.Add(view);
        }

        var hasMore = ids.Count > take;
        var next = hasMore && views.Count > 0
            ? new FollowCursor(views[^1].CreatedAtUtc, views[^1].Id).Encode()
            : null;
        return new FollowPage<PostView>(views, next, hasMore);
    }

    public async Task<PostCommandResult> UpdateAsync(
        Guid userId, Guid postId, UpdatePostRequest request, byte[] version, CancellationToken cancellationToken)
    {
        if (!PostFieldRules.TryNormalize(
                request.Caption, request.Location, request.Hashtags, request.TaggedUserIds, out var fields, out var errors))
            return new PostCommandResult.Invalid(errors);
        if (!await IsActiveAsync(userId, cancellationToken))
            return new PostCommandResult.Unavailable();

        // Serialize editors before checking the version or replacing associations. All writes belong
        // to this transaction, so a stale or failed edit cannot partially replace a post's hashtags.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var post = await db.Posts.FromSqlInterpolated($"""
            SELECT * FROM dbo.Posts WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = {postId} AND UserId = {userId}
            """).SingleOrDefaultAsync(cancellationToken);
        if (post is null || post.DeletedAtUtc is not null)
            return new PostCommandResult.NotFound();
        if (version.Length != post.RowVersion.Length
            || !System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(version, post.RowVersion))
            return new PostCommandResult.Stale();

        post.Caption = fields.Caption;
        post.Location = fields.Location;
        post.UpdatedAtUtc = clock.GetUtcNow().UtcDateTime;
        await db.PostHashtags.Where(link => link.PostId == postId).ExecuteDeleteAsync(cancellationToken);
        await db.PostUserTags.Where(tag => tag.PostId == postId).ExecuteDeleteAsync(cancellationToken);
        await AttachHashtagsAsync(postId, fields.Hashtags, post.UpdatedAtUtc, cancellationToken);
        var taggedUsers = await FilterTaggableAsync(userId, fields.TaggedUserIds, cancellationToken);
        foreach (var tagged in taggedUsers)
        {
            db.PostUserTags.Add(new PostUserTag
            {
                PostId = postId,
                TaggedUserId = tagged,
                CreatedAtUtc = post.UpdatedAtUtc
            });
        }

        PostView view;
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            foreach (var tagged in taggedUsers)
                await notifications.AddAsync(tagged, userId, NotificationKinds.PostTag, postId, null, cancellationToken);
            view = await ReadOwnedAsync(postId, userId, cancellationToken)
                ?? throw new InvalidOperationException("The updated post could not be projected.");
            await transaction.CommitAsync(cancellationToken);
            await notifications.FlushAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync(cancellationToken);
            return new PostCommandResult.Stale();
        }

        return new PostCommandResult.Ok(view);
    }

    public async Task<PostCommandResult> DeleteAsync(Guid userId, Guid postId, CancellationToken cancellationToken)
    {
        if (!await IsActiveAsync(userId, cancellationToken))
            return new PostCommandResult.Unavailable();
        var post = await db.Posts.SingleOrDefaultAsync(item => item.Id == postId && item.UserId == userId, cancellationToken);
        if (post is null)
            return new PostCommandResult.NotFound();
        if (post.DeletedAtUtc is not null)
            return new PostCommandResult.Removed();
        var now = clock.GetUtcNow().UtcDateTime;
        post.DeletedAtUtc = now;
        post.UpdatedAtUtc = now;
        await db.SaveChangesAsync(cancellationToken);
        return new PostCommandResult.Removed();
    }

    public async Task<PostCommandResult> ArchiveAsync(Guid userId, Guid postId, bool archive, CancellationToken cancellationToken)
    {
        if (!await IsActiveAsync(userId, cancellationToken))
            return new PostCommandResult.Unavailable();
        var post = await db.Posts.SingleOrDefaultAsync(item => item.Id == postId && item.UserId == userId, cancellationToken);
        if (post is null || post.DeletedAtUtc is not null)
            return new PostCommandResult.NotFound();
        if (archive && post.ArchivedAtUtc is not null)
            return new PostCommandResult.Conflict();
        if (!archive && post.ArchivedAtUtc is null)
            return new PostCommandResult.Conflict();
        var now = clock.GetUtcNow().UtcDateTime;
        post.ArchivedAtUtc = archive ? now : null;
        post.UpdatedAtUtc = now;
        await db.SaveChangesAsync(cancellationToken);
        return new PostCommandResult.Removed();
    }

    public async Task<AvatarFile?> OpenMediaAsync(Guid assetId, Guid viewerId, CancellationToken cancellationToken)
    {
        var row = await db.PostMedia.AsNoTracking()
            .Where(media => media.AssetId == assetId
                && media.Asset.ProcessingStatus == MediaProcessingStatus.Finalized
                && media.Asset.OwnerUserId == media.Post.UserId)
            .Select(media => new
            {
                media.PostId,
                media.Asset.StorageKey,
                media.Asset.ContentType,
                Post = media.Post
            })
            .SingleOrDefaultAsync(cancellationToken);
        if (row is null || !await db.CanViewPostAsync(row.Post, viewerId, cancellationToken))
            return null;
        var stream = await store.OpenReadAsync(row.StorageKey, cancellationToken);
        return stream is null ? null : new AvatarFile(stream, row.ContentType);
    }

    private async Task AttachHashtagsAsync(
        Guid postId, IReadOnlyList<(string Name, string Normalized)> hashtags, DateTime now, CancellationToken cancellationToken)
    {
        // Acquire unique-key range locks in a stable order across transactions. The guarded insert
        // allows concurrent posts to share one canonical Unicode hashtag without duplicate errors.
        foreach (var (name, normalized) in hashtags.OrderBy(tag => tag.Normalized, StringComparer.Ordinal))
        {
            var hashtagId = Guid.NewGuid();
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT dbo.Hashtags(Id, Name, NormalizedName, CreatedAtUtc)
                SELECT {hashtagId}, {name}, {normalized}, {now}
                WHERE NOT EXISTS (
                    SELECT 1 FROM dbo.Hashtags WITH (UPDLOCK, HOLDLOCK)
                    WHERE NormalizedName = {normalized});
                """, cancellationToken);
            var existingId = await db.Hashtags.AsNoTracking()
                .Where(tag => tag.NormalizedName == normalized)
                .Select(tag => tag.Id)
                .SingleAsync(cancellationToken);

            db.PostHashtags.Add(new PostHashtag { PostId = postId, HashtagId = existingId });
        }
    }

    private async Task<List<Guid>> FilterTaggableAsync(
        Guid callerId, IReadOnlyList<Guid> taggedUserIds, CancellationToken cancellationToken)
    {
        if (taggedUserIds.Count == 0)
            return [];
        var active = await db.Users.AsNoTracking()
            .Where(user => taggedUserIds.Contains(user.Id) && user.Id != callerId && !user.IsSuspended && user.UserName != null)
            .Select(user => user.Id)
            .ToListAsync(cancellationToken);
        if (active.Count == 0)
            return [];
        var blocked = await db.UserBlocks.AsNoTracking()
            .Where(block =>
                (block.BlockerId == callerId && active.Contains(block.BlockedId))
                || (block.BlockedId == callerId && active.Contains(block.BlockerId)))
            .Select(block => block.BlockerId == callerId ? block.BlockedId : block.BlockerId)
            .ToListAsync(cancellationToken);
        return active.Where(id => !blocked.Contains(id)).ToList();
    }

    private async Task<PostView?> ReadOwnedAsync(Guid postId, Guid ownerId, CancellationToken cancellationToken)
    {
        var exists = await db.Posts.AsNoTracking()
            .AnyAsync(post => post.Id == postId && post.UserId == ownerId && post.DeletedAtUtc == null, cancellationToken);
        return exists ? await ProjectAsync(postId, ownerId, cancellationToken) : null;
    }

    private async Task<PostView?> ProjectAsync(Guid postId, Guid? viewerId, CancellationToken cancellationToken) =>
        (await PostProjection.ReadAsync(db, db.Posts.AsNoTracking().Where(post => post.Id == postId), viewerId, cancellationToken))
            .SingleOrDefault();
    private Task<bool> IsActiveAsync(Guid userId, CancellationToken cancellationToken) =>
        db.Users.AnyAsync(user => user.Id == userId && !user.IsSuspended && user.UserName != null, cancellationToken);

    private async Task DeleteQuietlyAsync(string storageKey, CancellationToken cancellationToken)
    {
        try
        {
            await store.DeleteAsync(storageKey, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError("Post media cleanup failed; errorType {ErrorType}", exception.GetType().Name);
        }
    }

    private static async Task TryRollbackAsync(
        Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction, CancellationToken cancellationToken)
    {
        try
        {
            await transaction.RollbackAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
        }
    }

}
