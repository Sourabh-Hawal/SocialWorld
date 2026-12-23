using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Identity;
using Serilog;
using SocialWorld.Api.Configuration;
using SocialWorld.Api.Errors;
using SocialWorld.Api.Health;
using SocialWorld.Api.Logging;
using SocialWorld.Api.Middleware;
using SocialWorld.Api.Notifications;
using SocialWorld.Api.Messaging;
using SocialWorld.Infrastructure;
using SocialWorld.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);
var connection = builder.Configuration.GetConnectionString("SocialWorld");
if (string.IsNullOrWhiteSpace(connection))
{
    if (!builder.Environment.IsDevelopment())
        throw new InvalidOperationException("ConnectionStrings:SocialWorld is required outside Development.");
    connection = SqlServerConfiguration.DefaultConnectionString;
}
if (!builder.Environment.IsDevelopment())
{
    if (string.IsNullOrWhiteSpace(builder.Configuration["DataProtection:KeyDirectory"]))
        throw new InvalidOperationException("DataProtection:KeyDirectory is required outside Development so authentication and paging keys survive restarts.");
    if (string.IsNullOrWhiteSpace(builder.Configuration["Media:Root"]))
        throw new InvalidOperationException("Media:Root is required outside Development so uploaded files use persistent protected storage.");
}
builder.Services.AddInfrastructure(connection, builder.Configuration);
builder.Services.AddFoundation(builder.Configuration);
builder.Services.Configure<IdentityOptions>(options =>
    options.SignIn.RequireConfirmedEmail = !builder.Environment.IsDevelopment());
builder.Services.AddSerilog((services, logger) =>
    FoundationLogging.Configure(services, logger, builder.Environment.ContentRootPath));

var app = builder.Build();
app.UseMiddleware<CorrelationMiddleware>();
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseSerilogRequestLogging(options =>
{
    options.IncludeQueryInRequestPath = false;
    options.EnrichDiagnosticContext = (diagnostic, context) =>
    {
        diagnostic.Set("RequestPath", (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText ?? "(unmatched)");
        diagnostic.Set("CorrelationId", context.TraceIdentifier);
    };
});
app.UseExceptionHandler(new ExceptionHandlerOptions { SuppressDiagnosticsCallback = _ => true });
app.UseStatusCodePages(context => ApiProblems.WriteAsync(context.HttpContext, context.HttpContext.Response.StatusCode));
if (!app.Environment.IsDevelopment()) app.UseHsts();
app.UseHttpsRedirection();
app.UseRouting();
app.UseCors(FoundationServices.FrontendCorsPolicy);
if (app.Environment.IsDevelopment())
{
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "SocialWorld API v1");
        options.RoutePrefix = "swagger";
    });
    app.MapOpenApi().AllowAnonymous();
}
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();
app.MapControllers();
app.MapHub<NotificationsHub>("/hubs/notifications");
app.MapHub<MessagesHub>("/hubs/messages");
app.MapFoundationHealth();
app.Run();

public partial class Program { }
