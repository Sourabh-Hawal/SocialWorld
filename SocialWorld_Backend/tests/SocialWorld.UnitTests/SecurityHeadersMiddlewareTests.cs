using Microsoft.AspNetCore.Http;
using SocialWorld.Api.Middleware;
using Xunit;

namespace SocialWorld.UnitTests;

public sealed class SecurityHeadersMiddlewareTests
{
    [Fact]
    public async Task Api_responses_receive_browser_isolation_headers()
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/api/health/live";
        var middleware = new SecurityHeadersMiddleware(_ => Task.CompletedTask);

        await middleware.InvokeAsync(context);
        await context.Response.StartAsync();

        Assert.Equal("nosniff", context.Response.Headers.XContentTypeOptions.ToString());
        Assert.Equal("DENY", context.Response.Headers["X-Frame-Options"].ToString());
        Assert.Equal("no-referrer", context.Response.Headers["Referrer-Policy"].ToString());
        Assert.Equal("same-origin", context.Response.Headers["Cross-Origin-Opener-Policy"].ToString());
        Assert.Equal("same-site", context.Response.Headers["Cross-Origin-Resource-Policy"].ToString());
        Assert.Contains("default-src 'none'", context.Response.Headers["Content-Security-Policy"].ToString());
    }

    [Fact]
    public async Task Development_documentation_is_not_given_an_API_document_policy()
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/swagger/index.html";
        var middleware = new SecurityHeadersMiddleware(_ => Task.CompletedTask);

        await middleware.InvokeAsync(context);
        await context.Response.StartAsync();

        Assert.Equal("DENY", context.Response.Headers["X-Frame-Options"].ToString());
        Assert.False(context.Response.Headers.ContainsKey("Content-Security-Policy"));
    }
}
