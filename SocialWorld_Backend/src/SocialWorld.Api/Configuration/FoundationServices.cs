using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using SocialWorld.Api.Accounts;
using SocialWorld.Api.Errors;
using SocialWorld.Api.Explore;
using SocialWorld.Api.Follows;
using SocialWorld.Api.Feed;
using SocialWorld.Api.Engagement;
using SocialWorld.Api.Notifications;
using SocialWorld.Api.Messaging;
using SocialWorld.Api.Stories;
using SocialWorld.Api.Reels;
using SocialWorld.Api.Moderation;
using SocialWorld.Api.Admin;
using SocialWorld.Api.Search;
using SocialWorld.Api.Posts;
using SocialWorld.Api.Privacy;
using SocialWorld.Api.Health;
using SocialWorld.Api.OpenApi;
using SocialWorld.Api.Profiles;
using SocialWorld.Application.Media;
using SocialWorld.Application.Profiles;
using SocialWorld.Domain.Accounts;
using SocialWorld.Infrastructure.Identity;
using SocialWorld.Infrastructure.Media;
using SocialWorld.Infrastructure.Persistence;

namespace SocialWorld.Api.Configuration;

public static class FoundationServices
{
    public const string FrontendCorsPolicy = "Frontend";

    public static IServiceCollection AddFoundation(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<JwtSettings>().BindConfiguration("Jwt")
            .Validate(settings => !string.IsNullOrWhiteSpace(settings.Issuer), "Jwt:Issuer is required.")
            .Validate(settings => !string.IsNullOrWhiteSpace(settings.Audience), "Jwt:Audience is required.")
            .Validate(JwtSettings.HasStrongKey, "Jwt:SigningKey must be Base64 with at least 32 bytes; configure user secrets or environment.")
            .ValidateOnStart();
        services.AddOptions<CorsSettings>().BindConfiguration("Cors")
            .Validate(CorsSettings.HasExactOrigins, "Cors:AllowedOrigins must contain exact HTTP(S) origins without paths, wildcards or trailing slashes.")
            .ValidateOnStart();
        services.AddOptions<RateLimitSettings>().BindConfiguration("RateLimiting")
            .Validate(RateLimitSettings.IsValid, "Rate limiting values are outside the supported bounds.")
            .ValidateOnStart();
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<AuthenticationTokenService>();
        services.AddOptions<MediaStorageOptions>().BindConfiguration("Media")
            .Validate(static options => options.MaxAvatarBytes is > 0 and <= 10L * 1024 * 1024,
                "Media:MaxAvatarBytes must be between 1 byte and 10 MiB.")
            .Validate(static options => options.MaxPostImageBytes is > 0 and <= 10L * 1024 * 1024,
                "Media:MaxPostImageBytes must be between 1 byte and 10 MiB.")
            .Validate(static options => options.MaxImagesPerPost is >= 1 and <= 10,
                "Media:MaxImagesPerPost must be between 1 and 10.")
            .Validate(static options => options.MaxStoryBytes is > 0 and <= 100L * 1024 * 1024,
                "Media:MaxStoryBytes must be between 1 byte and 100 MiB.")
            .Validate(static options => options.MaxStoryDurationSeconds is >= 1 and <= 300,
                "Media:MaxStoryDurationSeconds must be between 1 and 300 seconds.")
            .Validate(static options => options.MaxReelBytes is > 0 and <= 100L * 1024 * 1024,
                "Media:MaxReelBytes must be between 1 byte and 100 MiB.")
            .Validate(static options => options.MaxReelDurationSeconds is >= 1 and <= 300,
                "Media:MaxReelDurationSeconds must be between 1 and 300 seconds.")
            .ValidateOnStart();
        services.AddSingleton<IMediaFileStore, LocalMediaFileStore>();
        services.AddScoped<UserProfileService>();
        services.AddScoped<FollowService>();
        services.AddScoped<BlockService>();
        services.AddScoped<SettingsService>();
        services.AddScoped<PostService>();
        services.AddScoped<FeedPaging>();
        services.AddScoped<FeedService>();
        services.AddScoped<EngagementPaging>();
        services.AddScoped<EngagementService>();
        services.AddScoped<SearchPaging>();
        services.AddScoped<SearchService>();
        services.AddScoped<ExplorePaging>();
        services.AddScoped<ExploreService>();
        services.AddScoped<NotificationPaging>();
        services.AddScoped<NotificationWriter>();
        services.AddScoped<NotificationService>();
        services.AddScoped<MessagingPaging>();
        services.AddScoped<MessagingService>();
        services.AddScoped<StoryPaging>();
        services.AddScoped<StoryService>();
        services.AddScoped<ReelService>();
        services.AddScoped<ReportPaging>();
        services.AddScoped<ReportService>();
        services.AddScoped<AdminPaging>();
        services.AddScoped<AdminService>();
        services.AddSignalR();
        services.AddScoped<IUserProfileProvisioner>(provider => provider.GetRequiredService<UserProfileService>());

        services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
        {
            context.ProblemDetails.Instance = context.HttpContext.Request.Path;
            context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier;
        });
        services.AddExceptionHandler<ApiExceptionHandler>();
        services.AddControllers().ConfigureApiBehaviorOptions(options =>
        {
            options.InvalidModelStateResponseFactory = context =>
            {
                var errors = context.ModelState.Where(pair => pair.Value?.Errors.Count > 0)
                    .ToDictionary(pair => pair.Key, _ => new[] { "The supplied value is invalid." });
                var problem = new ValidationProblemDetails(errors)
                {
                    Status = 400, Title = "Validation failed", Type = "about:blank",
                    Detail = "One or more supplied values are invalid.", Instance = context.HttpContext.Request.Path
                };
                problem.Extensions["traceId"] = context.HttpContext.TraceIdentifier;
                return new BadRequestObjectResult(problem) { ContentTypes = { "application/problem+json" } };
            };
        });

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtSettings>>((options, configured) =>
            {
                var jwt = configured.Value;
                options.MapInboundClaims = false;
                options.IncludeErrorDetails = false;
                options.SaveToken = false;
                options.RequireHttpsMetadata = true;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true, ValidIssuer = jwt.Issuer,
                    ValidateAudience = true, ValidAudience = jwt.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Convert.FromBase64String(jwt.SigningKey)),
                    ValidateLifetime = true, RequireExpirationTime = true, RequireSignedTokens = true,
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256], ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = "sub", RoleClaimType = "role"
                };
                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        var accessToken = context.Request.Query["access_token"];
                        var path = context.HttpContext.Request.Path;
                        if (!string.IsNullOrEmpty(accessToken)
                            && (path.StartsWithSegments("/hubs/notifications") || path.StartsWithSegments("/hubs/messages")))
                            context.Token = accessToken;
                        return Task.CompletedTask;
                    },
                    OnTokenValidated = async context =>
                    {
                        if (!Guid.TryParse(context.Principal?.FindFirst("sub")?.Value, out var userId))
                        {
                            context.Fail("A valid subject is required.");
                            return;
                        }

                        var sessionClaim = context.Principal?.FindFirst(JwtRegisteredClaimNames.Sid)?.Value
                            ?? context.Principal?.FindFirst("sid")?.Value;
                        if (string.IsNullOrWhiteSpace(sessionClaim))
                            return;
                        if (!Guid.TryParse(sessionClaim, out var sessionId))
                        {
                            context.Fail("A valid session is required.");
                            return;
                        }

                        var db = context.HttpContext.RequestServices.GetRequiredService<SocialWorldDbContext>();
                        var now = context.HttpContext.RequestServices.GetRequiredService<TimeProvider>().GetUtcNow().UtcDateTime;
                        var session = await db.AuthSessions
                            .Include(value => value.User)
                            .SingleOrDefaultAsync(value => value.Id == sessionId, context.HttpContext.RequestAborted);
                        if (session is null
                            || session.UserId != userId
                            || session.RevokedAtUtc is not null
                            || session.AbsoluteExpiresAtUtc <= now
                            || session.User.IsSuspended)
                        {
                            context.Fail("The authentication session is no longer active.");
                            return;
                        }

                        var tokenRole = context.Principal?.FindFirst("role")?.Value;
                        if (string.IsNullOrWhiteSpace(tokenRole))
                        {
                            context.Fail("The authentication session is no longer active.");
                            return;
                        }

                        var userManager = context.HttpContext.RequestServices.GetRequiredService<UserManager<ApplicationUser>>();
                        var roles = await userManager.GetRolesAsync(session.User);
                        if (!roles.Contains(tokenRole, StringComparer.Ordinal))
                            context.Fail("The authentication session is no longer active.");
                    },
                    OnChallenge = async context =>
                    {
                        context.HandleResponse();
                        context.Response.Headers.WWWAuthenticate = "Bearer";
                        await ApiProblems.WriteAsync(context.HttpContext, 401);
                    },
                    OnForbidden = context => ApiProblems.WriteAsync(context.HttpContext, 403)
                };
            });
        services.AddAuthorization(options =>
        {
            options.FallbackPolicy = new AuthorizationPolicyBuilder(JwtBearerDefaults.AuthenticationScheme)
                .RequireAuthenticatedUser().Build();
            options.AddPolicy("AdminOnly", policy => policy.RequireRole(SystemRoles.Admin));
            options.AddPolicy("Moderation", policy => policy.RequireRole(SystemRoles.Admin, SystemRoles.Moderator));
        });

        services.AddCors(options => options.AddPolicy(FrontendCorsPolicy, policy =>
        {
            var settings = configuration.GetSection("Cors").Get<CorsSettings>() ?? new CorsSettings();
            if (!CorsSettings.HasExactOrigins(settings)) throw new OptionsValidationException("Cors", typeof(CorsSettings), ["Exact origins are required."]);
            policy.WithOrigins(settings.AllowedOrigins)
                .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE", "OPTIONS")
                .WithHeaders("Authorization", "Content-Type", "X-Correlation-ID", "X-CSRF-Token", "If-Match")
                .WithExposedHeaders("X-Correlation-ID", "Retry-After", "ETag").AllowCredentials();
        }));
        services.AddRateLimiter(options =>
        {
            var settings = configuration.GetSection("RateLimiting").Get<RateLimitSettings>() ?? new();
            options.RejectionStatusCode = 429;

            static string PartitionKey(HttpContext context, string purpose)
            {
                var user = context.User.FindFirst("sub")?.Value;
                var address = context.Connection.RemoteIpAddress?.ToString() ?? "local";
                // Public auth endpoints use the client address; authenticated routes
                // use both account and address to avoid one compromised client
                // exhausting every session for an account.
                return user is { Length: > 0 }
                    ? purpose + ":user:" + user + ":ip:" + address
                    : purpose + ":ip:" + address;
            }

            static FixedWindowRateLimiterOptions Window(int permitLimit, int windowSeconds)
                => new()
                {
                    PermitLimit = permitLimit,
                    Window = TimeSpan.FromSeconds(windowSeconds),
                    QueueLimit = 0,
                    AutoReplenishment = true
                };

            options.AddPolicy("auth", context => RateLimitPartition.GetFixedWindowLimiter(
                PartitionKey(context, "auth"), _ => Window(settings.AuthPermitLimit, settings.AuthWindowSeconds)));
            options.AddPolicy("media", context => RateLimitPartition.GetFixedWindowLimiter(
                PartitionKey(context, "media"), _ => Window(settings.MediaPermitLimit, settings.MediaWindowSeconds)));
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
            {
                var key = context.User.Identity?.IsAuthenticated == true
                    ? "user:" + context.User.FindFirst("sub")!.Value
                    : "ip:" + (context.Connection.RemoteIpAddress?.ToString() ?? "local");
                return RateLimitPartition.GetFixedWindowLimiter(key, _ => Window(settings.PermitLimit, settings.WindowSeconds));
            });
            options.OnRejected = async (context, cancellationToken) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                    context.HttpContext.Response.Headers.RetryAfter = Math.Ceiling(retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);
                await ApiProblems.WriteAsync(context.HttpContext, 429);
            };
        });
        services.AddHealthChecks().AddCheck<DatabaseReadinessHealthCheck>("database",
            tags: ["ready"], timeout: TimeSpan.FromSeconds(5));
        services.AddOpenApi("v1", FoundationOpenApi.Configure);
        services.AddHttpsRedirection(options => options.HttpsPort = configuration.GetValue("Http:HttpsPort", 7443));
        return services;
    }
}
