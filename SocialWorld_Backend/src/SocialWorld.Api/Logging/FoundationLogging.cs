using Serilog;
using Serilog.Events;
using Serilog.Formatting.Compact;

namespace SocialWorld.Api.Logging;

public static class FoundationLogging
{
    public static void Configure(IServiceProvider services, LoggerConfiguration logger, string contentRoot)
    {
        var configuration = services.GetRequiredService<IConfiguration>();
        logger.MinimumLevel.Information()
            .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
            .MinimumLevel.Override("Microsoft.AspNetCore.Hosting", LogEventLevel.Warning)
            .MinimumLevel.Override("Microsoft.AspNetCore.Authentication", LogEventLevel.Fatal)
            .MinimumLevel.Override("Microsoft.IdentityModel", LogEventLevel.Fatal)
            .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Fatal)
            // Safe application boundaries log error types; do not serialize raw exception messages.
            .Filter.ByIncludingOnly(entry => entry.Exception is null)
            .Enrich.FromLogContext()
            .ReadFrom.Services(services)
            .WriteTo.Console(new RenderedCompactJsonFormatter());

        if (configuration.GetValue("Logging:FileEnabled", true))
        {
            var path = Path.GetFullPath(Path.Combine(contentRoot, "..", "..", "logs", "socialworld-.json"));
            logger.WriteTo.File(new CompactJsonFormatter(), path, rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 7, fileSizeLimitBytes: 10_000_000, rollOnFileSizeLimit: true, shared: true);
        }
    }
}
