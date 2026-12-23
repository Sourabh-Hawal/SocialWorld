using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using SocialWorld.Application.Common.Persistence;

namespace SocialWorld.Infrastructure.Persistence;

/// <summary>Verifies connectivity, migration history and the account schema using reads only.</summary>
public sealed class DatabaseReadinessProbe(SocialWorldDbContext context) : IDatabaseReadinessProbe
{
    public async Task<bool> IsReadyAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            var canConnect = await context.Database.CanConnectAsync(cancellationToken);
            // CanConnectAsync can translate provider exceptions into false, including cancellation.
            cancellationToken.ThrowIfCancellationRequested();
            if (!canConnect)
                return false;

            var pendingMigrations = await context.Database.GetPendingMigrationsAsync(cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            if (pendingMigrations.Any())
                return false;

            // History alone cannot establish that the required tables and application columns exist.
            // Bound reads work for both empty and populated tables without loading account secrets.
            await context.Users.AsNoTracking()
                .OrderBy(user => user.Id)
                .Select(user => new
                {
                    user.Id,
                    user.UserName,
                    user.NormalizedUserName,
                    user.Email,
                    user.NormalizedEmail,
                    user.DisplayName,
                    user.CreatedAtUtc,
                    user.IsSuspended
                })
                .Take(1)
                .ToListAsync(cancellationToken);
            await context.Roles.AsNoTracking()
                .OrderBy(role => role.Id)
                .Select(role => new { role.Id, role.Name, role.NormalizedName })
                .Take(1)
                .ToListAsync(cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();
            return true;
        }
        catch (DbException)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return false;
        }
    }
}
