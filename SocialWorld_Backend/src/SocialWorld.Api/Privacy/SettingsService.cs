using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using SocialWorld.Api.Follows;
using SocialWorld.Infrastructure.Persistence;

namespace SocialWorld.Api.Privacy;

public sealed class SettingsService(SocialWorldDbContext db, FollowService follows)
{
    public async Task<SettingsView?> ReadAsync(Guid userId, CancellationToken cancellationToken)
    {
        if (!await IsActiveAsync(userId, cancellationToken))
            return null;

        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT dbo.UserSettings(UserId)
            SELECT {userId}
            WHERE NOT EXISTS (
                SELECT 1 FROM dbo.UserSettings WITH (UPDLOCK, HOLDLOCK) WHERE UserId = {userId});
            """, cancellationToken);
        return await ProjectAsync(userId, cancellationToken);
    }

    public async Task<SettingsCommandResult> UpdateAsync(
        Guid userId, UpdateSettingsRequest request, byte[] version, CancellationToken cancellationToken)
    {
        if (!SettingsRules.TryNormalize(request, out var theme, out var errors))
            return new SettingsCommandResult.Invalid(errors);
        if (!await IsActiveAsync(userId, cancellationToken))
            return new SettingsCommandResult.Unavailable();

        var settings = await db.UserSettings.SingleOrDefaultAsync(item => item.UserId == userId, cancellationToken);
        if (settings is null
            || version.Length != settings.RowVersion.Length
            || !CryptographicOperations.FixedTimeEquals(version, settings.RowVersion))
        {
            return new SettingsCommandResult.Stale();
        }

        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.ReadCommitted, cancellationToken);
        if (request.IsPrivate is bool isPrivate)
            settings.IsPrivate = isPrivate;
        if (theme is not null)
            settings.Theme = theme;
        settings.UpdatedAtUtc = DateTime.UtcNow;
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync(cancellationToken);
            db.ChangeTracker.Clear();
            return new SettingsCommandResult.Stale();
        }

        if (request.IsPrivate == false)
            await follows.ApprovePendingAsync(userId, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        db.ChangeTracker.Clear();
        return new SettingsCommandResult.Ok(await ProjectAsync(userId, cancellationToken));
    }

    private async Task<SettingsView> ProjectAsync(Guid userId, CancellationToken cancellationToken)
    {
        var row = await db.UserSettings.AsNoTracking()
            .Where(item => item.UserId == userId)
            .Select(item => new { item.IsPrivate, item.Theme, item.RowVersion })
            .SingleAsync(cancellationToken);
        return new SettingsView(row.IsPrivate, row.Theme, Convert.ToBase64String(row.RowVersion));
    }

    private Task<bool> IsActiveAsync(Guid userId, CancellationToken cancellationToken) =>
        db.Users.AnyAsync(user => user.Id == userId && !user.IsSuspended && user.UserName != null, cancellationToken);
}

public abstract record SettingsCommandResult
{
    private SettingsCommandResult()
    {
    }

    public sealed record Ok(SettingsView Settings) : SettingsCommandResult;
    public sealed record Invalid(IReadOnlyDictionary<string, string[]> Errors) : SettingsCommandResult;
    public sealed record Stale : SettingsCommandResult;
    public sealed record Unavailable : SettingsCommandResult;
}
