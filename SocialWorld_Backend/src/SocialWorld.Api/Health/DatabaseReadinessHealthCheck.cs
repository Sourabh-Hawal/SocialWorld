using Microsoft.Extensions.Diagnostics.HealthChecks;
using SocialWorld.Application.Common.Persistence;

namespace SocialWorld.Api.Health;

public sealed class DatabaseReadinessHealthCheck(IServiceScopeFactory scopes,
    ILogger<DatabaseReadinessHealthCheck> logger) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var probe = scope.ServiceProvider.GetRequiredService<IDatabaseReadinessProbe>();
            return await probe.IsReadyAsync(cancellationToken)
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Unhealthy("Database is unavailable or its schema is not current.");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (Exception exception)
        {
            logger.LogWarning("Database readiness failed with {ExceptionType}", exception.GetType().FullName);
            return HealthCheckResult.Unhealthy("Database is unavailable.");
        }
    }
}
