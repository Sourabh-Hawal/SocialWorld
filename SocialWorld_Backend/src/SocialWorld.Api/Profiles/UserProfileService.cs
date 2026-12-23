using System.Security.Cryptography;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SocialWorld.Api.Follows;
using SocialWorld.Api.Privacy;
using SocialWorld.Application.Media;
using SocialWorld.Application.Profiles;
using SocialWorld.Infrastructure.Identity;
using SocialWorld.Infrastructure.Media;
using SocialWorld.Infrastructure.Persistence;
using SocialWorld.Infrastructure.Persistence.Posts;
using SocialWorld.Infrastructure.Persistence.Profiles;

namespace SocialWorld.Api.Profiles;

public sealed class UserProfileService(
    SocialWorldDbContext db,
    IMediaFileStore store,
    IOptions<MediaStorageOptions> mediaOptions,
    ILogger<UserProfileService> logger) : IUserProfileProvisioner
{
    public async Task CreateEmptyAsync(Guid userId, CancellationToken cancellationToken)
    {
        if (await db.UserProfiles.AnyAsync(profile => profile.UserId == userId, cancellationToken))
            return;

        var profile = new UserProfile
        {
            UserId = userId,
            UpdatedAtUtc = DateTime.UtcNow
        };
        db.UserProfiles.Add(profile);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsDuplicate(exception))
        {
            db.Entry(profile).State = EntityState.Detached;
        }
        catch
        {
            db.Entry(profile).State = EntityState.Detached;
            throw;
        }
    }

    public async Task DeleteIfExistsAsync(Guid userId, CancellationToken cancellationToken)
    {
        db.ChangeTracker.Clear();
        await db.UserProfiles.Where(profile => profile.UserId == userId).ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<ProfileView?> ReadByUsernameAsync(string username, Guid? callerId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(username))
            return null;
        var trimmed = username.Trim();
        if (trimmed.Length is < 3 or > 30 || trimmed.Any(character => !char.IsAsciiLetterOrDigit(character) && character != '_'))
            return null;

        var normalized = trimmed.ToUpperInvariant();
        var user = await db.Users.AsNoTracking()
            .Where(account => account.NormalizedUserName == normalized)
            .Select(account => new AccountRow(account.Id, account.UserName!, account.DisplayName, account.CreatedAtUtc, account.IsSuspended))
            .SingleOrDefaultAsync(cancellationToken);
        if (user is null || user.IsSuspended || string.IsNullOrWhiteSpace(user.Username))
            return null;
        if (callerId == user.Id)
            await CreateEmptyAsync(user.Id, cancellationToken);
        var block = callerId is Guid viewer ? await db.StateAsync(viewer, user.Id, cancellationToken) : BlockState.None;
        if (block == BlockState.TargetBlockedViewer)
            return null;
        return await ProjectAsync(user, callerId, cancellationToken, block == BlockState.ViewerBlockedTarget);
    }

    public async Task<ProfileCommandResult> UpdateAsync(
        Guid userId, UpdateProfileRequest request, byte[] version, CancellationToken cancellationToken)
    {
        if (!ProfileFieldRules.TryNormalize(
                request.DisplayName, request.Bio, request.Website, request.Location, out var fields, out var errors))
        {
            return new ProfileCommandResult.Invalid(errors);
        }

        var user = await db.Users.SingleOrDefaultAsync(account => account.Id == userId, cancellationToken);
        if (user is null || user.IsSuspended || string.IsNullOrWhiteSpace(user.UserName))
            return new ProfileCommandResult.Unavailable();

        await CreateEmptyAsync(userId, cancellationToken);
        var profile = await db.UserProfiles.SingleAsync(item => item.UserId == userId, cancellationToken);
        if (version.Length != profile.RowVersion.Length
            || !CryptographicOperations.FixedTimeEquals(version, profile.RowVersion))
        {
            return new ProfileCommandResult.Stale();
        }

        user.DisplayName = fields.DisplayName;
        profile.Bio = fields.Bio;
        profile.Website = fields.Website;
        profile.Location = fields.Location;
        profile.UpdatedAtUtc = DateTime.UtcNow;
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return new ProfileCommandResult.Stale();
        }

        return new ProfileCommandResult.Ok(await ProjectAsync(ToRow(user), userId, cancellationToken));
    }

    public async Task<ProfileCommandResult> UploadAvatarAsync(
        Guid userId, ReadOnlyMemory<byte> content, CancellationToken cancellationToken)
    {
        var user = await db.Users.AsNoTracking()
            .Where(account => account.Id == userId)
            .Select(account => new AccountRow(account.Id, account.UserName!, account.DisplayName, account.CreatedAtUtc, account.IsSuspended))
            .SingleOrDefaultAsync(cancellationToken);
        if (user is null || user.IsSuspended || string.IsNullOrWhiteSpace(user.Username))
            return new ProfileCommandResult.Unavailable();
        if (content.Length == 0)
            return new ProfileCommandResult.CorruptImage();
        if (content.Length > mediaOptions.Value.MaxAvatarBytes)
            return new ProfileCommandResult.TooLarge();

        AvatarImage image;
        try
        {
            image = AvatarImageSanitizer.Inspect(content.Span);
        }
        catch (AvatarImageRejectedException exception)
        {
            return exception.Reason switch
            {
                AvatarRejection.Unsupported => new ProfileCommandResult.UnsupportedMedia(),
                AvatarRejection.Dimensions => new ProfileCommandResult.RejectedDimensions(),
                _ => new ProfileCommandResult.CorruptImage()
            };
        }

        if (image.Bytes.Length > mediaOptions.Value.MaxAvatarBytes)
            return new ProfileCommandResult.TooLarge();

        await CreateEmptyAsync(userId, cancellationToken);
        var assetId = Guid.NewGuid();
        var key = $"avatars/{userId:N}/{assetId:N}";
        await store.StageAsync(key, image.Bytes, cancellationToken);
        var committed = false;
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var expected = await db.UserProfiles.AsNoTracking()
                .Where(profile => profile.UserId == userId)
                .Select(profile => profile.AvatarAssetId)
                .SingleAsync(cancellationToken);
            var now = DateTime.UtcNow;
            db.MediaAssets.Add(new MediaAsset
            {
                Id = assetId,
                OwnerUserId = userId,
                StorageKey = key,
                ContentType = image.ContentType,
                ByteLength = image.Bytes.Length,
                Width = image.Width,
                Height = image.Height,
                ProcessingStatus = MediaProcessingStatus.Staged,
                CreatedAtUtc = now
            });
            await db.SaveChangesAsync(cancellationToken);
            await store.FinalizeAsync(key, cancellationToken);
            var staged = await db.MediaAssets.SingleAsync(asset => asset.Id == assetId, cancellationToken);
            staged.ProcessingStatus = MediaProcessingStatus.Finalized;
            await db.SaveChangesAsync(cancellationToken);

            var updated = expected is null
                ? await db.Database.ExecuteSqlInterpolatedAsync($"""
                    UPDATE dbo.UserProfiles
                    SET AvatarAssetId = {assetId}, UpdatedAtUtc = {now}
                    WHERE UserId = {userId} AND AvatarAssetId IS NULL
                    """, cancellationToken)
                : await db.Database.ExecuteSqlInterpolatedAsync($"""
                    UPDATE dbo.UserProfiles
                    SET AvatarAssetId = {assetId}, UpdatedAtUtc = {now}
                    WHERE UserId = {userId} AND AvatarAssetId = {expected}
                    """, cancellationToken);
            if (updated != 1)
            {
                await transaction.RollbackAsync(cancellationToken);
                await store.DeleteAsync(key, cancellationToken);
                return new ProfileCommandResult.Conflict();
            }

            string? previousKey = null;
            if (expected is Guid previousId)
            {
                var previous = await db.MediaAssets.SingleOrDefaultAsync(asset => asset.Id == previousId, cancellationToken);
                if (previous is not null)
                {
                    previousKey = previous.StorageKey;
                    db.MediaAssets.Remove(previous);
                    await db.SaveChangesAsync(cancellationToken);
                }
            }

            await transaction.CommitAsync(cancellationToken);
            committed = true;
            if (previousKey is not null)
                await DeleteQuietlyAsync(previousKey, cancellationToken);
            db.ChangeTracker.Clear();
            return new ProfileCommandResult.Ok(await ProjectAsync(user, userId, cancellationToken));
        }
        catch
        {
            if (!committed)
            {
                await TryRollbackAsync(transaction, cancellationToken);
                await DeleteQuietlyAsync(key, cancellationToken);
            }

            throw;
        }
    }

    public async Task<ProfileCommandResult> RemoveAvatarAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await db.Users.AsNoTracking()
            .Where(account => account.Id == userId)
            .Select(account => new AccountRow(account.Id, account.UserName!, account.DisplayName, account.CreatedAtUtc, account.IsSuspended))
            .SingleOrDefaultAsync(cancellationToken);
        if (user is null || user.IsSuspended)
            return new ProfileCommandResult.Unavailable();

        await CreateEmptyAsync(userId, cancellationToken);
        var expected = await db.UserProfiles.AsNoTracking()
            .Where(profile => profile.UserId == userId)
            .Select(profile => profile.AvatarAssetId)
            .SingleAsync(cancellationToken);
        if (expected is null)
            return new ProfileCommandResult.Removed();

        var committed = false;
        string? previousKey = null;
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var now = DateTime.UtcNow;
            var updated = await db.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE dbo.UserProfiles
                SET AvatarAssetId = NULL, UpdatedAtUtc = {now}
                WHERE UserId = {userId} AND AvatarAssetId = {expected}
                """, cancellationToken);
            if (updated != 1)
            {
                await transaction.RollbackAsync(cancellationToken);
                var current = await db.UserProfiles.AsNoTracking()
                    .Where(profile => profile.UserId == userId)
                    .Select(profile => profile.AvatarAssetId)
                    .SingleAsync(cancellationToken);
                return current is null
                    ? new ProfileCommandResult.Removed()
                    : new ProfileCommandResult.Conflict();
            }

            var previous = await db.MediaAssets.SingleOrDefaultAsync(asset => asset.Id == expected, cancellationToken);
            if (previous is not null)
            {
                previousKey = previous.StorageKey;
                db.MediaAssets.Remove(previous);
                await db.SaveChangesAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
            committed = true;
            if (previousKey is not null)
                await DeleteQuietlyAsync(previousKey, cancellationToken);
            return new ProfileCommandResult.Removed();
        }
        catch
        {
            if (!committed)
                await TryRollbackAsync(transaction, cancellationToken);
            throw;
        }
    }

    /// <summary>Avatars belong to the minimal public profile, so privacy does not hide them; a block does.</summary>
    public async Task<AvatarFile?> OpenAvatarAsync(Guid assetId, Guid viewerId, CancellationToken cancellationToken)
    {
        var asset = await db.UserProfiles.AsNoTracking()
            .Where(profile => profile.AvatarAssetId == assetId
                && !profile.User.IsSuspended
                && profile.AvatarAsset!.ProcessingStatus == MediaProcessingStatus.Finalized
                && !db.UserBlocks.Any(block =>
                    (block.BlockerId == viewerId && block.BlockedId == profile.UserId)
                    || (block.BlockerId == profile.UserId && block.BlockedId == viewerId)))
            .Select(profile => new { profile.AvatarAsset!.StorageKey, profile.AvatarAsset.ContentType })
            .SingleOrDefaultAsync(cancellationToken);
        if (asset is null)
            return null;
        var stream = await store.OpenReadAsync(asset.StorageKey, cancellationToken);
        return stream is null ? null : new AvatarFile(stream, asset.ContentType);
    }

    /// <summary>
    /// Owners and approved followers see everything. Anyone else sees the minimal public profile of a private
    /// account (name and avatar). A viewer who blocked the account sees only its name, so the block can be undone.
    /// </summary>
    private async Task<ProfileView> ProjectAsync(
        AccountRow user, Guid? callerId, CancellationToken cancellationToken, bool viewerBlocked = false)
    {
        var isPrivate = await db.UserSettings.AnyAsync(
            settings => settings.UserId == user.Id && settings.IsPrivate, cancellationToken);
        string? relationship = null;
        if (callerId is Guid viewer)
        {
            relationship = viewer == user.Id
                ? FollowRelationship.Self
                : viewerBlocked
                    ? FollowRelationship.Blocked
                    : await db.UserFollows.AnyAsync(
                        follow => follow.FollowerId == viewer && follow.FollowedId == user.Id, cancellationToken)
                        ? FollowRelationship.Following
                        : await db.FollowRequests.AnyAsync(
                            request => request.RequesterId == viewer && request.TargetId == user.Id, cancellationToken)
                            ? FollowRelationship.Requested
                            : FollowRelationship.None;
        }

        var restricted = viewerBlocked
            || (isPrivate && relationship is not (FollowRelationship.Self or FollowRelationship.Following));
        int? followerCount = null;
        int? followingCount = null;
        if (!restricted)
        {
            followerCount = await db.UserFollows.CountAsync(
                follow => follow.FollowedId == user.Id && !follow.Follower.IsSuspended, cancellationToken);
            followingCount = await db.UserFollows.CountAsync(
                follow => follow.FollowerId == user.Id && !follow.Followed.IsSuspended, cancellationToken);
        }

        var profile = await db.UserProfiles.AsNoTracking()
            .Where(item => item.UserId == user.Id)
            .Select(item => new
            {
                item.Bio,
                item.Website,
                item.Location,
                item.AvatarAssetId,
                item.RowVersion,
                Status = item.AvatarAsset == null ? (byte?)null : item.AvatarAsset.ProcessingStatus
            })
            .SingleOrDefaultAsync(cancellationToken);
        string? avatarUrl = !viewerBlocked
            && profile is { AvatarAssetId: Guid assetId, Status: MediaProcessingStatus.Finalized }
            ? $"/api/media/{assetId:D}"
            : null;
        int? postCount = null;
        if (!restricted)
        {
            postCount = await db.Posts.CountAsync(
                post => post.UserId == user.Id && post.DeletedAtUtc == null && post.ArchivedAtUtc == null,
                cancellationToken);
        }

        return new ProfileView(
            user.Id,
            user.Username,
            user.DisplayName,
            restricted ? null : profile?.Bio,
            restricted ? null : profile?.Website,
            restricted ? null : profile?.Location,
            user.JoinedAtUtc,
            postCount,
            followerCount,
            followingCount,
            avatarUrl,
            restricted || profile is null ? null : Convert.ToBase64String(profile.RowVersion),
            isPrivate,
            relationship,
            restricted);
    }

    private async Task DeleteQuietlyAsync(string storageKey, CancellationToken cancellationToken)
    {
        try
        {
            await store.DeleteAsync(storageKey, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(
                "Stored profile picture cleanup failed; errorType {ErrorType}",
                exception.GetType().Name);
        }
    }

    private static async Task TryRollbackAsync(Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction,
        CancellationToken cancellationToken)
    {
        try
        {
            await transaction.RollbackAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // The transaction may already have been rolled back by the provider.
        }
    }

    private static AccountRow ToRow(ApplicationUser user) =>
        new(user.Id, user.UserName!, user.DisplayName, user.CreatedAtUtc, user.IsSuspended);

    private static bool IsDuplicate(DbUpdateException exception)
    {
        for (var current = exception.InnerException; current is not null; current = current.InnerException)
        {
            if (current is SqlException sql && sql.Number is 2601 or 2627)
                return true;
        }

        return false;
    }

    private sealed record AccountRow(Guid Id, string Username, string DisplayName, DateTime JoinedAtUtc, bool IsSuspended);
}

public abstract record ProfileCommandResult
{
    private ProfileCommandResult()
    {
    }

    public sealed record Ok(ProfileView Profile) : ProfileCommandResult;
    public sealed record Invalid(IReadOnlyDictionary<string, string[]> Errors) : ProfileCommandResult;
    public sealed record Unavailable : ProfileCommandResult;
    public sealed record Stale : ProfileCommandResult;
    public sealed record TooLarge : ProfileCommandResult;
    public sealed record UnsupportedMedia : ProfileCommandResult;
    public sealed record CorruptImage : ProfileCommandResult;
    public sealed record RejectedDimensions : ProfileCommandResult;
    public sealed record Conflict : ProfileCommandResult;
    public sealed record Removed : ProfileCommandResult;
}

public sealed record AvatarFile(Stream Content, string ContentType);
