using System.Diagnostics;
using Serilog.Context;

namespace SocialWorld.Api.Middleware;

public sealed class CorrelationMiddleware(RequestDelegate next)
{
    public const string HeaderName = "X-Correlation-ID";

    public async Task InvokeAsync(HttpContext context)
    {
        var supplied = context.Request.Headers[HeaderName];
        var candidate = supplied.Count == 1 ? supplied[0] : null;
        var valid = candidate is { Length: > 0 and <= 64 }
            && candidate.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '_' or '-');
        var id = valid ? candidate! : Activity.Current?.TraceId.ToString() ?? Guid.NewGuid().ToString("N");
        context.TraceIdentifier = id;
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = id;
            context.Response.Headers.XContentTypeOptions = "nosniff";
            if (context.Request.Path.StartsWithSegments("/api"))
                context.Response.Headers.CacheControl = "no-store";
            return Task.CompletedTask;
        });
        using (LogContext.PushProperty("CorrelationId", id))
            await next(context);
    }
}
