using System.Collections.Concurrent;
using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Security.Claims;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using SocialWorld.Infrastructure.Persistence;
using Microsoft.IdentityModel.Tokens;
using Serilog.Core;
using Serilog.Events;
using SocialWorld.Application.Common.Persistence;

namespace SocialWorld.IntegrationTests;

internal sealed class ApiTestFactory(
    string connectionString,
    string environment = "Production",
    bool includeTestControllers = true,
    IReadOnlyDictionary<string, string?>? overrides = null,
    IDatabaseReadinessProbe? readinessProbe = null,
    DbCommandInterceptor? commands = null) : WebApplicationFactory<global::Program>
{
    private readonly string mediaRoot = Path.Combine(Path.GetTempPath(), "SocialWorld.Tests", Guid.NewGuid().ToString("N"));
    // Synthetic material confined to the test assembly; never an application default or real credential.
    internal static readonly byte[] SigningKey = Enumerable.Repeat((byte)0x42, 64).ToArray();

    internal ApiLogSink Logs { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(environment);
        var settings = new Dictionary<string, string?>
        {
            ["ConnectionStrings:SocialWorld"] = connectionString,
            ["Jwt:Issuer"] = "SocialWorld",
            ["Jwt:Audience"] = "SocialWorld.Client",
            ["Jwt:SigningKey"] = Convert.ToBase64String(SigningKey),
            ["Cors:AllowedOrigins:0"] = "https://localhost:5173",
            ["RateLimiting:PermitLimit"] = "120",
            ["RateLimiting:WindowSeconds"] = "60",
            ["Logging:FileEnabled"] = "false",
            ["Media:Root"] = mediaRoot,
            ["DataProtection:KeyDirectory"] = Path.Combine(mediaRoot, "keys")
        };
        if (overrides is not null)
        {
            foreach (var setting in overrides)
            {
                settings[setting.Key] = setting.Value;
            }
        }

        foreach (var setting in settings)
        {
            builder.UseSetting(setting.Key, setting.Value);
        }
        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(settings));
        builder.ConfigureTestServices(services =>
        {
            if (commands is not null)
                services.ConfigureDbContext<SocialWorldDbContext>(options => options.AddInterceptors(commands));
            services.AddSingleton<ILogEventSink>(Logs);
            if (includeTestControllers)
            {
                services.AddControllers().AddApplicationPart(typeof(ApiContractController).Assembly);
            }
            if (readinessProbe is not null)
            {
                services.RemoveAll<IDatabaseReadinessProbe>();
                services.AddSingleton(readinessProbe);
            }
        });
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        DeleteMediaRoot();
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            DeleteMediaRoot();
    }

    private void DeleteMediaRoot()
    {
        try
        {
            if (Directory.Exists(mediaRoot))
                Directory.Delete(mediaRoot, recursive: true);
        }
        catch (IOException)
        {
            // A stream from the last response can still hold a file. The next test uses a new root.
        }
    }

    internal HttpClient CreateHttpsClient() => CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        AllowAutoRedirect = false
    });

    internal static HttpRequestMessage AuthorizedRequest(HttpMethod method, string path, string? token = null)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token ?? Token());
        return request;
    }

    internal static string Token(
        string role = "User",
        string? subject = null,
        string issuer = "SocialWorld",
        string audience = "SocialWorld.Client",
        byte[]? signingKey = null,
        string algorithm = SecurityAlgorithms.HmacSha256,
        DateTime? notBefore = null,
        DateTime? expires = null,
        bool includeExpiration = true,
        string? sessionId = null)
    {
        var now = DateTime.UtcNow;
        List<Claim> claims = [new("sub", subject ?? Guid.NewGuid().ToString()), new("role", role)];
        if (sessionId is not null)
            claims.Add(new Claim("sid", sessionId));
        var payload = new JwtPayload(issuer, audience, claims,
            notBefore ?? now.AddMinutes(-1), expires ?? now.AddMinutes(5), now);
        if (!includeExpiration)
        {
            payload.Remove(JwtRegisteredClaimNames.Exp);
        }
        var header = new JwtHeader(new SigningCredentials(
            new SymmetricSecurityKey(signingKey ?? SigningKey), algorithm));
        return new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(header, payload));
    }
}

internal sealed class ApiLogSink : ILogEventSink
{
    private readonly ConcurrentQueue<LogEvent> events = new();

    public void Emit(LogEvent logEvent) => events.Enqueue(logEvent);

    internal string ReadAll() => string.Join(Environment.NewLine, events.Select(logEvent =>
        logEvent.RenderMessage() + " " + logEvent.Exception + " " +
        string.Join(" ", logEvent.Properties.Select(property => property.Key + "=" + property.Value))));
}

internal sealed class ApiReadinessProbe(bool ready = true, bool throws = false) : IDatabaseReadinessProbe
{
    private int calls;

    internal int Calls => Volatile.Read(ref calls);

    public Task<bool> IsReadyAsync(CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref calls);
        cancellationToken.ThrowIfCancellationRequested();
        return throws
            ? Task.FromException<bool>(new InvalidOperationException(ApiCanaries.Database))
            : Task.FromResult(ready);
    }
}

internal static class ApiCanaries
{
    internal const string Query = "CANARY_QUERY_f48caaf1";
    internal const string Body = "CANARY_BODY_c592ad04";
    internal const string Authorization = "CANARY_AUTH_09c9ee26";
    internal const string Cookie = "CANARY_COOKIE_f29a30ce";
    internal const string Exception = "CANARY_EXCEPTION_e2899c87";
    internal const string Validation = "CANARY_VALIDATION_d2259832";
    internal const string Database = "CANARY_DATABASE_3b0e7c4e";
}
