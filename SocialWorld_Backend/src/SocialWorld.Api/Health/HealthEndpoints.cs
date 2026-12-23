using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace SocialWorld.Api.Health;

public sealed record HealthStatusResponse(string Status);

public static class HealthEndpoints
{
    public static void MapFoundationHealth(this WebApplication app)
    {
        app.MapGet("/api/health/live", () => TypedResults.Ok(new HealthStatusResponse("Healthy")))
            .AllowAnonymous().WithName("Liveness").WithTags("Health")
            .WithSummary("Check that the API process is responding without checking dependencies.");

        app.MapGet("/api/health/ready", async (HealthCheckService checks, CancellationToken cancellationToken) =>
            {
                var report = await checks.CheckHealthAsync(check => check.Tags.Contains("ready"), cancellationToken);
                return Results.Json(new HealthStatusResponse(report.Status.ToString()),
                    statusCode: report.Status == HealthStatus.Healthy ? 200 : 503);
            })
            .AllowAnonymous().WithName("Readiness").WithTags("Health")
            .WithSummary("Check database connectivity and the installed application schema.")
            .Produces<HealthStatusResponse>(200).Produces<HealthStatusResponse>(503);
    }
}
