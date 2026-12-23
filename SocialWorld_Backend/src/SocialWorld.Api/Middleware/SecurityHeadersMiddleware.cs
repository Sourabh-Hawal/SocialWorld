namespace SocialWorld.Api.Middleware;

/// <summary>
/// Applies response protections at the API boundary. The frontend owns its own
/// document policy; API responses still need explicit browser isolation because
/// they can be opened directly or embedded by an unexpected origin.
/// </summary>
public sealed class SecurityHeadersMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var headers = context.Response.Headers;
        headers.XContentTypeOptions = "nosniff";
        headers["X-Frame-Options"] = "DENY";
        headers["Referrer-Policy"] = "no-referrer";
        headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), payment=()";
        headers["Cross-Origin-Opener-Policy"] = "same-origin";
        // The browser app and API are separate origins during development and
        // commonly separate subdomains in deployment; same-site keeps CORS
        // media reads possible without making resources cross-site public.
        headers["Cross-Origin-Resource-Policy"] = "same-site";

        // JSON and media API responses never need to execute as a document.
        // Keep the development Swagger document usable by limiting this to
        // the application API and health endpoints.
        if (context.Request.Path.StartsWithSegments("/api")
            || context.Request.Path.StartsWithSegments("/hubs"))
        {
            headers["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none'; base-uri 'none'";
        }

        await next(context);
    }
}
