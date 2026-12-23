using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using SocialWorld.Application.Common.Email;
using SocialWorld.Application.Common.Persistence;
using SocialWorld.Domain.Accounts;
using SocialWorld.Infrastructure.Identity;
using SocialWorld.Infrastructure.Email;
using SocialWorld.Infrastructure.Persistence;
using Xunit;

namespace SocialWorld.IntegrationTests;

[Collection(SqlServerCollection.Name)]
public sealed class ApiFoundationTests(SqlServerFixture fixture)
{
    private const string Probe = "/__tests/api-contract";
    private ApiTestFactory Factory(string environment = "Production", bool controllers = true,
        IReadOnlyDictionary<string, string?>? overrides = null, IDatabaseReadinessProbe? readiness = null)
        => new(fixture.Database(true).ConnectionString, environment, controllers, overrides, readiness);

    [Theory]
    [InlineData("live")]
    [InlineData("ready")]
    public async Task Anonymous_health_uses_the_real_runtime_and_sql_schema(string check)
    {
        await using var factory = Factory(controllers: false);
        using var client = factory.CreateHttpsClient();
        using var response = await client.GetAsync("/api/health/" + check);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Healthy", body.GetProperty("status").GetString());
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Contains("no-store", response.Headers.CacheControl!.ToString());
    }

    [Fact]
    public async Task Liveness_does_not_call_the_database_probe()
    {
        var probe = new ApiReadinessProbe(throws: true);
        await using var factory = Factory(readiness: probe);
        using var client = factory.CreateHttpsClient();
        using var response = await client.GetAsync("/api/health/live");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(0, probe.Calls);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Readiness_failure_is_503_without_database_details(bool throws)
    {
        var probe = new ApiReadinessProbe(ready: false, throws: throws);
        await using var factory = Factory(readiness: probe);
        using var client = factory.CreateHttpsClient();
        using var response = await client.GetAsync("/api/health/ready");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var text = await response.Content.ReadAsStringAsync();
        Assert.Contains("Unhealthy", text);
        Assert.DoesNotContain(ApiCanaries.Database, text + factory.Logs.ReadAll());
        Assert.DoesNotContain("localdb", text, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(1, probe.Calls);
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("malformed")]
    [InlineData("issuer")]
    [InlineData("audience")]
    [InlineData("signature")]
    [InlineData("expired")]
    [InlineData("future")]
    [InlineData("algorithm")]
    [InlineData("expiration")]
    [InlineData("subject")]
    public async Task Bearer_validation_fails_closed_with_safe_401(string failure)
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        var token = failure switch
        {
            "malformed" => ApiCanaries.Authorization,
            "issuer" => ApiTestFactory.Token(issuer: "wrong"),
            "audience" => ApiTestFactory.Token(audience: "wrong"),
            "signature" => ApiTestFactory.Token(signingKey: Enumerable.Repeat((byte)0x43, 64).ToArray()),
            "expired" => ApiTestFactory.Token(notBefore: DateTime.UtcNow.AddMinutes(-10), expires: DateTime.UtcNow.AddMinutes(-5)),
            "future" => ApiTestFactory.Token(notBefore: DateTime.UtcNow.AddMinutes(2)),
            "algorithm" => ApiTestFactory.Token(algorithm: SecurityAlgorithms.HmacSha512),
            "expiration" => ApiTestFactory.Token(includeExpiration: false),
            "subject" => ApiTestFactory.Token(subject: "invalid-subject"),
            _ => string.Empty
        };
        using var request = new HttpRequestMessage(HttpMethod.Get, Probe + "/authenticated");
        if (failure != "missing") request.Headers.Authorization = new("Bearer", token);
        using var response = await client.SendAsync(request);
        await AssertProblemAsync(response, 401);
        Assert.Equal("Bearer", response.Headers.WwwAuthenticate.Single().Scheme);
        Assert.DoesNotContain(ApiCanaries.Authorization, await response.Content.ReadAsStringAsync() + factory.Logs.ReadAll());
    }

    [Fact]
    public async Task Valid_bearer_retains_explicit_sub_and_role_claim_types()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        var id = Guid.NewGuid().ToString();
        using var request = ApiTestFactory.AuthorizedRequest(HttpMethod.Get, Probe + "/authenticated",
            ApiTestFactory.Token(subject: id));
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(id, body.GetProperty("subject").GetString());
        Assert.Equal("User", body.GetProperty("role").GetString());
        Assert.Equal(JsonValueKind.Null, body.GetProperty("mappedNameIdentifier").ValueKind);
    }

    [Theory]
    [InlineData("User", 403)]
    [InlineData("Moderator", 403)]
    [InlineData("Admin", 200)]
    public async Task Admin_policy_requires_the_admin_role(string role, int expected)
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        using var request = ApiTestFactory.AuthorizedRequest(HttpMethod.Get, Probe + "/admin", ApiTestFactory.Token(role: role));
        using var response = await client.SendAsync(request);
        Assert.Equal(expected, (int)response.StatusCode);
        if (expected == 403) await AssertProblemAsync(response, 403);
    }

    [Fact]
    public async Task Query_tokens_do_not_authenticate_requests()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        using var response = await client.GetAsync(Probe + "/authenticated?access_token=" + ApiTestFactory.Token());
        await AssertProblemAsync(response, 401);
    }

    [Theory]
    [InlineData("missing", 404)]
    [InlineData("method", 405)]
    public async Task Unhandled_http_statuses_have_problem_details(string kind, int status)
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        using var request = ApiTestFactory.AuthorizedRequest(kind == "method" ? HttpMethod.Post : HttpMethod.Get,
            kind == "method" ? "/api/health/live" : "/not-a-route");
        using var response = await client.SendAsync(request);
        await AssertProblemAsync(response, status);
    }

    [Fact]
    public async Task Model_validation_omits_unsafe_annotation_messages()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        using var response = await client.PostAsJsonAsync(Probe + "/validation", new { });
        var body = await AssertProblemAsync(response, 400);
        Assert.NotEmpty(body.GetProperty("errors").EnumerateObject());
        Assert.DoesNotContain(ApiCanaries.Validation, await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Errors_and_logs_exclude_query_body_cookie_authorization_and_exception_secrets()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, Probe + "/throw?access_token=" + ApiCanaries.Query);
        request.Content = JsonContent.Create(new { secret = ApiCanaries.Body });
        request.Headers.Authorization = new("Bearer", ApiCanaries.Authorization);
        request.Headers.Add("Cookie", "refresh=" + ApiCanaries.Cookie);
        request.Headers.Add("X-Correlation-ID", "safe-client-correlation");
        using var response = await client.SendAsync(request);
        var body = await AssertProblemAsync(response, 500);
        Assert.Equal("safe-client-correlation", body.GetProperty("traceId").GetString());
        var text = await response.Content.ReadAsStringAsync() + factory.Logs.ReadAll();
        foreach (var canary in new[] { ApiCanaries.Query, ApiCanaries.Body, ApiCanaries.Authorization, ApiCanaries.Cookie, ApiCanaries.Exception })
            Assert.DoesNotContain(canary, text);
        Assert.Contains("Unhandled request failure", factory.Logs.ReadAll());
        Assert.Contains("safe-client-correlation", factory.Logs.ReadAll());
        Assert.DoesNotContain("?", body.GetProperty("instance").GetString()!);
    }

    [Theory]
    [InlineData("safe_client-1.2", true)]
    [InlineData("not a valid identifier", false)]
    [InlineData("", false)]
    public async Task Correlation_ids_are_validated_and_returned(string supplied, bool accepted)
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/health/live");
        request.Headers.TryAddWithoutValidation("X-Correlation-ID", supplied);
        using var response = await client.SendAsync(request);
        var returned = response.Headers.GetValues("X-Correlation-ID").Single();
        Assert.Matches("^[A-Za-z0-9_.-]{1,64}$", returned);
        if (accepted) Assert.Equal(supplied, returned);
        else Assert.NotEqual(supplied, returned);
    }

    [Theory]
    [InlineData("https://localhost:5173", true)]
    [InlineData("https://evil.example", false)]
    public async Task Cors_allows_only_the_exact_configured_origin(string origin, bool allowed)
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/health/live");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "GET");
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(allowed, response.Headers.Contains("Access-Control-Allow-Origin"));
        if (allowed) Assert.Equal(origin, response.Headers.GetValues("Access-Control-Allow-Origin").Single());
    }

    [Fact]
    public async Task Fixed_window_rejection_is_429_with_retry_and_cors_headers()
    {
        await using var factory = Factory(overrides: new Dictionary<string, string?> { ["RateLimiting:PermitLimit"] = "2" });
        using var client = factory.CreateHttpsClient();
        for (var index = 0; index < 2; index++)
        {
            using var allowed = await client.GetAsync("/api/health/live");
            Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
        }
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/health/live");
        request.Headers.Add("Origin", "https://localhost:5173");
        using var response = await client.SendAsync(request);
        await AssertProblemAsync(response, 429);
        Assert.NotNull(response.Headers.RetryAfter);
        Assert.Equal("https://localhost:5173", response.Headers.GetValues("Access-Control-Allow-Origin").Single());
    }

    [Fact]
    public async Task Http_redirects_to_https()
    {
        await using var factory = Factory();
        using var client = factory.CreateClient(new() { BaseAddress = new Uri("http://localhost"), AllowAutoRedirect = false });
        using var response = await client.GetAsync("/api/health/live");
        Assert.Equal(HttpStatusCode.TemporaryRedirect, response.StatusCode);
        Assert.Equal("https", response.Headers.Location!.Scheme);
        Assert.Equal(7443, response.Headers.Location.Port);
    }

    [Fact]
    public async Task Development_openapi_and_swagger_describe_real_public_foundation_and_auth()
    {
        await using var factory = Factory("Development", controllers: false);
        using var client = factory.CreateHttpsClient();
        using var response = await client.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var paths = body.GetProperty("paths");
        Assert.Equal(63, paths.EnumerateObject().Count());
        foreach (var endpoint in new[]
        {
            "/api/health/live", "/api/health/ready", "/api/auth/csrf", "/api/auth/register",
            "/api/auth/login", "/api/auth/refresh", "/api/auth/forgot-password", "/api/auth/reset-password",
            "/api/auth/send-verification-email", "/api/auth/verify-email", "/api/profiles/{username}",
            "/api/users/{userId}/followers", "/api/users/{userId}/following",
            "/api/users/{userId}/posts"
        })
        {
            var operation = paths.GetProperty(endpoint).EnumerateObject().Single().Value;
            Assert.False(operation.TryGetProperty("security", out var security) && security.GetArrayLength() > 0);
        }
        var anonymousPostGet = paths.GetProperty("/api/posts/{postId}").GetProperty("get");
        Assert.False(anonymousPostGet.TryGetProperty("security", out var postSecurity) && postSecurity.GetArrayLength() > 0);
        var logoutOperation = paths.GetProperty("/api/auth/logout").GetProperty("post");
        Assert.True(paths.GetProperty("/api/feed").GetProperty("get").GetProperty("security").GetArrayLength() > 0);
        Assert.True(paths.GetProperty("/api/search").GetProperty("get").GetProperty("security").GetArrayLength() > 0);
        Assert.True(paths.GetProperty("/api/hashtags/{name}/posts").GetProperty("get").GetProperty("security").GetArrayLength() > 0);
        Assert.True(paths.GetProperty("/api/explore").GetProperty("get").GetProperty("security").GetArrayLength() > 0);
        Assert.True(paths.GetProperty("/api/notifications").GetProperty("get").GetProperty("security").GetArrayLength() > 0);
        Assert.True(paths.GetProperty("/api/notifications/unread-count").GetProperty("get").GetProperty("security").GetArrayLength() > 0);
        Assert.True(paths.GetProperty("/api/notifications/{notificationId}/read").GetProperty("put").GetProperty("security").GetArrayLength() > 0);
        Assert.True(paths.GetProperty("/api/notifications/read-all").GetProperty("post").GetProperty("security").GetArrayLength() > 0);
        Assert.True(logoutOperation.GetProperty("security").GetArrayLength() > 0);
        var changePasswordOperation = paths.GetProperty("/api/auth/change-password").GetProperty("post");
        Assert.True(changePasswordOperation.GetProperty("security").GetArrayLength() > 0);
        var currentAccountOperation = paths.GetProperty("/api/auth/me").GetProperty("get");
        Assert.True(currentAccountOperation.GetProperty("security").GetArrayLength() > 0);
        foreach (var secured in new (string Path, string Method)[]
        {
            ("/api/profiles/me", "patch"),
            ("/api/profiles/me/avatar", "post"),
            ("/api/profiles/me/avatar", "delete"),
            ("/api/media/{assetId}", "get"),
            ("/api/follows/{userId}", "put"),
            ("/api/follows/{userId}", "delete"),
            ("/api/follow-requests", "get"),
            ("/api/follow-requests/{requestId}/approve", "post"),
            ("/api/follow-requests/{requestId}", "delete"),
            ("/api/settings/me/private", "put"),
            ("/api/settings/me/private", "delete"),
            ("/api/settings/me", "get"),
            ("/api/settings/me", "patch"),
            ("/api/blocks", "get"),
            ("/api/blocks/{userId}", "put"),
            ("/api/blocks/{userId}", "delete"),
            ("/api/posts", "post"),
            ("/api/posts/{postId}", "patch"),
            ("/api/posts/{postId}", "delete"),
            ("/api/posts/{postId}/archive", "put"),
            ("/api/posts/{postId}/archive", "delete")
        })
        {
            var operation = paths.GetProperty(secured.Path).GetProperty(secured.Method);
            Assert.True(operation.GetProperty("security").GetArrayLength() > 0);
        }
        Assert.Equal("bearer", body.GetProperty("components").GetProperty("securitySchemes").GetProperty("Bearer").GetProperty("scheme").GetString());
        using var swagger = await client.GetAsync("/swagger/index.html");
        Assert.Equal(HttpStatusCode.OK, swagger.StatusCode);
        Assert.Contains("Swagger UI", await swagger.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("/openapi/v1.json")]
    [InlineData("/swagger/index.html")]
    [InlineData("/__tests/api-contract/authenticated")]
    public async Task Production_has_no_docs_or_test_controller_routes(string path)
    {
        await using var factory = Factory(controllers: false);
        using var client = factory.CreateHttpsClient();
        using var request = ApiTestFactory.AuthorizedRequest(HttpMethod.Get, path);
        using var response = await client.SendAsync(request);
        await AssertProblemAsync(response, 404);
    }

    [Theory]
    [InlineData("Jwt:SigningKey", "")]
    [InlineData("Jwt:SigningKey", "invalid-base64")]
    [InlineData("Jwt:SigningKey", "dG9vLXNob3J0")]
    [InlineData("Jwt:Issuer", "")]
    [InlineData("Cors:AllowedOrigins:0", "https://localhost:5173/")]
    [InlineData("Cors:AllowedOrigins:0", "https://*.example.test")]
    [InlineData("RateLimiting:PermitLimit", "0")]
    public async Task Invalid_startup_settings_are_rejected(string setting, string value)
    {
        await using var factory = Factory(overrides: new Dictionary<string, string?> { [setting] = value });
        var failure = await Record.ExceptionAsync(() => Task.Run(() => { using var client = factory.CreateHttpsClient(); }));
        Assert.NotNull(failure);
    }

    [Fact]
    public async Task Registration_creates_an_unconfirmed_user_with_the_default_role()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        var suffix = Guid.NewGuid().ToString("N");
        var username = "user_" + suffix[..20];
        var email = $"{username}@example.test";
        var password = "S0cialWorld!123";

        using var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            displayName = "New SocialWorld User",
            username,
            email,
            password,
            confirmPassword = password
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var id = body.GetProperty("id").GetGuid();
        Assert.Equal(username, body.GetProperty("username").GetString());
        Assert.Equal(email, body.GetProperty("email").GetString());
        Assert.False(body.GetProperty("emailConfirmed").GetBoolean());
        Assert.Equal("User", body.GetProperty("role").GetString());

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SocialWorldDbContext>();
        var user = await db.Users.SingleAsync(value => value.Id == id);
        var role = await db.Roles.SingleAsync(value => value.Name == "User");
        Assert.Equal(username, user.UserName);
        Assert.False(user.EmailConfirmed);
        Assert.True(await db.UserRoles.AnyAsync(value => value.UserId == id && value.RoleId == role.Id));
    }

    [Fact]
    public async Task Registration_rejects_invalid_username_without_writing_an_account()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        using var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            displayName = "Invalid User",
            username = "bad-name",
            email = $"invalid-{Guid.NewGuid():N}@example.test",
            password = "S0cialWorld!123",
            confirmPassword = "S0cialWorld!123"
        });

        await AssertProblemAsync(response, 400);
    }

    [Fact]
    public async Task Registration_returns_conflict_for_a_duplicate_email()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        var suffix = Guid.NewGuid().ToString("N");
        var request = new
        {
            displayName = "Duplicate Check",
            username = "duplicate_" + suffix[..18],
            email = $"duplicate-{suffix}@example.test",
            password = "S0cialWorld!123",
            confirmPassword = "S0cialWorld!123"
        };

        using var first = await client.PostAsJsonAsync("/api/auth/register", request);
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        using var duplicate = await client.PostAsJsonAsync("/api/auth/register", new
        {
            request.displayName,
            username = "another_" + suffix[..17],
            request.email,
            request.password,
            request.confirmPassword
        });

        var problem = await AssertProblemAsync(duplicate, 409);
        Assert.Equal("Account already exists.", problem.GetProperty("title").GetString());
    }

    [Fact]
    public async Task Login_returns_access_token_and_refresh_cookie_with_session_state()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        var suffix = Guid.NewGuid().ToString("N");
        var username = "login_" + suffix[..20];
        var email = $"{username}@example.test";
        var password = "S0cialWorld!123";

        using var registration = await client.PostAsJsonAsync("/api/auth/register", new
        {
            displayName = "Confirmed Login User",
            username,
            email,
            password,
            confirmPassword = password
        });
        Assert.Equal(HttpStatusCode.Created, registration.StatusCode);
        var registrationBody = await registration.Content.ReadFromJsonAsync<JsonElement>();
        var userId = registrationBody.GetProperty("id").GetGuid();

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await userManager.FindByIdAsync(userId.ToString());
            Assert.NotNull(user);
            user!.EmailConfirmed = true;
            Assert.True((await userManager.UpdateAsync(user)).Succeeded);
            Assert.True(user.LockoutEnabled);
            Assert.True(await userManager.CheckPasswordAsync(user, password));
        }

        using var response = await client.PostAsJsonAsync("/api/auth/login", new { email, password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var account = body.GetProperty("account");
        Assert.Equal(userId, account.GetProperty("id").GetGuid());
        Assert.Equal(username, account.GetProperty("username").GetString());
        Assert.Equal("User", account.GetProperty("role").GetString());
        Assert.True(body.TryGetProperty("accessToken", out var accessToken));
        Assert.False(string.IsNullOrWhiteSpace(accessToken.GetString()));
        Assert.True(body.TryGetProperty("expiresAtUtc", out _));
        Assert.True(response.Headers.Contains("Set-Cookie"));

        await using var dbScope = factory.Services.CreateAsyncScope();
        var db = dbScope.ServiceProvider.GetRequiredService<SocialWorldDbContext>();
        var session = await db.AuthSessions.SingleAsync(value => value.UserId == userId);
        Assert.Single(await db.RefreshTokens.Where(token => token.SessionId == session.Id).ToListAsync());
    }

    [Fact]
    public async Task Login_wrong_password_increments_access_failures_and_locks_the_account()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        var suffix = Guid.NewGuid().ToString("N");
        var username = "lock_" + suffix[..20];
        var email = $"{username}@example.test";
        var password = "S0cialWorld!123";

        using var registration = await client.PostAsJsonAsync("/api/auth/register", new
        {
            displayName = "Lockout Login User",
            username,
            email,
            password,
            confirmPassword = password
        });
        Assert.Equal(HttpStatusCode.Created, registration.StatusCode);
        var registrationBody = await registration.Content.ReadFromJsonAsync<JsonElement>();
        var userId = registrationBody.GetProperty("id").GetGuid();

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await userManager.FindByIdAsync(userId.ToString());
            Assert.NotNull(user);
            user!.EmailConfirmed = true;
            Assert.True((await userManager.UpdateAsync(user)).Succeeded);
        }

        for (var attempt = 0; attempt < 4; attempt++)
        {
            using var response = await client.PostAsJsonAsync("/api/auth/login", new
            {
                email,
                password = "WrongPassword!1"
            });
            await AssertProblemAsync(response, 401);
        }

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SocialWorldDbContext>();
            var user = await db.Users.SingleAsync(value => value.Id == userId);
            Assert.Equal(4, user.AccessFailedCount);
            Assert.Null(user.LockoutEnd);
        }

        using var fifthFailure = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email,
            password = "WrongPassword!1"
        });
        await AssertProblemAsync(fifthFailure, 401);

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SocialWorldDbContext>();
            var user = await db.Users.SingleAsync(value => value.Id == userId);
            Assert.Equal(0, user.AccessFailedCount);
            Assert.True(user.LockoutEnd > DateTimeOffset.UtcNow);
        }

        using var lockedResponse = await client.PostAsJsonAsync("/api/auth/login", new { email, password });
        await AssertProblemAsync(lockedResponse, 401);
    }

    [Fact]
    public async Task Login_requires_confirmed_email_and_validates_credentials_without_disclosure()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        var suffix = Guid.NewGuid().ToString("N");
        var email = $"unconfirmed_{suffix}@example.test";
        var password = "S0cialWorld!123";

        using var registration = await client.PostAsJsonAsync("/api/auth/register", new
        {
            displayName = "Unconfirmed Login User",
            username = "unconfirmed_" + suffix[..18],
            email,
            password,
            confirmPassword = password
        });
        Assert.Equal(HttpStatusCode.Created, registration.StatusCode);

        using var unconfirmed = await client.PostAsJsonAsync("/api/auth/login", new { email, password });
        var unauthorized = await AssertProblemAsync(unconfirmed, 401);
        Assert.Equal("Invalid credentials.", unauthorized.GetProperty("title").GetString());
        Assert.DoesNotContain(email, await unconfirmed.Content.ReadAsStringAsync());

        var unknownEmail = $"missing-{suffix}@example.test";
        using var unknown = await client.PostAsJsonAsync("/api/auth/login", new { email = unknownEmail, password });
        var unknownProblem = await AssertProblemAsync(unknown, 401);
        Assert.Equal("Invalid credentials.", unknownProblem.GetProperty("title").GetString());
        Assert.DoesNotContain(unknownEmail, await unknown.Content.ReadAsStringAsync());

        using var invalid = await client.PostAsJsonAsync("/api/auth/login", new { email, password = "short" });
        await AssertProblemAsync(invalid, 400);
    }

    [Fact]
    public async Task Csrf_bootstrap_sets_a_secure_double_submit_cookie()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        using var response = await client.GetAsync("/api/auth/csrf");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var token = body.GetProperty("token").GetString();
        Assert.False(string.IsNullOrWhiteSpace(token));
        var cookie = CookiePair(response, "__Host-sw_csrf");
        Assert.EndsWith(token, cookie, StringComparison.Ordinal);
        var setCookie = response.Headers.GetValues("Set-Cookie").Single(value => value.StartsWith("__Host-sw_csrf=", StringComparison.Ordinal));
        Assert.Contains("secure", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("httponly", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", setCookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Refresh_rotates_the_cookie_atomically_and_replay_revokes_the_session_family()
    {
        await using var factory = Factory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false,
            HandleCookies = false
        });
        var suffix = Guid.NewGuid().ToString("N");
        var username = "refresh_" + suffix[..19];
        var email = $"{username}@example.test";
        var password = "S0cialWorld!123";

        using var registration = await client.PostAsJsonAsync("/api/auth/register", new
        {
            displayName = "Refresh User",
            username,
            email,
            password,
            confirmPassword = password
        });
        Assert.Equal(HttpStatusCode.Created, registration.StatusCode);
        var registrationBody = await registration.Content.ReadFromJsonAsync<JsonElement>();
        var userId = registrationBody.GetProperty("id").GetGuid();
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await userManager.FindByIdAsync(userId.ToString());
            Assert.NotNull(user);
            user!.EmailConfirmed = true;
            Assert.True((await userManager.UpdateAsync(user)).Succeeded);
        }

        using var csrfResponse = await client.GetAsync("/api/auth/csrf");
        var csrfBody = await csrfResponse.Content.ReadFromJsonAsync<JsonElement>();
        var csrfToken = csrfBody.GetProperty("token").GetString()!;
        var csrfCookie = CookiePair(csrfResponse, "__Host-sw_csrf");

        using var loginRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login");
        loginRequest.Content = JsonContent.Create(new { email, password });
        loginRequest.Headers.Add("Origin", "https://localhost:5173");
        loginRequest.Headers.Add("X-CSRF-Token", csrfToken);
        loginRequest.Headers.Add("Cookie", csrfCookie);
        using var loginResponse = await client.SendAsync(loginRequest);
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        var loginBody = await loginResponse.Content.ReadFromJsonAsync<JsonElement>();
        var accessToken = loginBody.GetProperty("accessToken").GetString()!;
        var originalRefreshCookie = CookiePair(loginResponse, "__Host-sw_refresh");

        using var missingCsrf = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh");
        missingCsrf.Headers.Add("Origin", "https://localhost:5173");
        missingCsrf.Headers.Add("Cookie", originalRefreshCookie);
        using var missingCsrfResponse = await client.SendAsync(missingCsrf);
        await AssertProblemAsync(missingCsrfResponse, 403);

        using var refreshRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh");
        refreshRequest.Headers.Add("Origin", "https://localhost:5173");
        refreshRequest.Headers.Add("X-CSRF-Token", csrfToken);
        refreshRequest.Headers.Add("Cookie", csrfCookie + "; " + originalRefreshCookie);
        using var refreshResponse = await client.SendAsync(refreshRequest);
        Assert.Equal(HttpStatusCode.OK, refreshResponse.StatusCode);
        Assert.NotEqual(accessToken, (await refreshResponse.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString());
        var successorRefreshCookie = CookiePair(refreshResponse, "__Host-sw_refresh");
        Assert.NotEqual(originalRefreshCookie, successorRefreshCookie);

        using var replayRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh");
        replayRequest.Headers.Add("Origin", "https://localhost:5173");
        replayRequest.Headers.Add("X-CSRF-Token", csrfToken);
        replayRequest.Headers.Add("Cookie", csrfCookie + "; " + originalRefreshCookie);
        using var replayResponse = await client.SendAsync(replayRequest);
        await AssertProblemAsync(replayResponse, 401);

        using var authenticated = ApiTestFactory.AuthorizedRequest(HttpMethod.Get, Probe + "/authenticated", accessToken);
        using var revokedResponse = await client.SendAsync(authenticated);
        await AssertProblemAsync(revokedResponse, 401);

        await using var dbScope = factory.Services.CreateAsyncScope();
        var db = dbScope.ServiceProvider.GetRequiredService<SocialWorldDbContext>();
        var session = await db.AuthSessions.SingleAsync(value => value.UserId == userId);
        Assert.NotNull(session.RevokedAtUtc);
        Assert.All(await db.RefreshTokens.Where(token => token.SessionId == session.Id).ToListAsync(), token => Assert.NotNull(token.RevokedAtUtc));
    }

    [Fact]
    public async Task Concurrent_refresh_requests_accept_one_token_and_revoke_the_family_on_replay()
    {
        await using var factory = Factory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false,
            HandleCookies = false
        });
        var suffix = Guid.NewGuid().ToString("N");
        var username = "refreshrace_" + suffix[..16];
        var email = $"{username}@example.test";
        const string password = "S0cialWorld!123";

        using var registration = await client.PostAsJsonAsync("/api/auth/register", new
        {
            displayName = "Refresh Race User",
            username,
            email,
            password,
            confirmPassword = password
        });
        Assert.Equal(HttpStatusCode.Created, registration.StatusCode);
        var userId = (await registration.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await userManager.FindByIdAsync(userId.ToString());
            Assert.NotNull(user);
            user!.EmailConfirmed = true;
            Assert.True((await userManager.UpdateAsync(user)).Succeeded);
        }

        using var csrfResponse = await client.GetAsync("/api/auth/csrf");
        var csrfToken = (await csrfResponse.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString()!;
        var csrfCookie = CookiePair(csrfResponse, "__Host-sw_csrf");
        using var loginRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new { email, password })
        };
        loginRequest.Headers.Add("Origin", "https://localhost:5173");
        loginRequest.Headers.Add("X-CSRF-Token", csrfToken);
        loginRequest.Headers.Add("Cookie", csrfCookie);
        using var loginResponse = await client.SendAsync(loginRequest);
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        var originalRefreshCookie = CookiePair(loginResponse, "__Host-sw_refresh");

        async Task<HttpResponseMessage> SendRefreshAsync()
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh");
            request.Headers.Add("Origin", "https://localhost:5173");
            request.Headers.Add("X-CSRF-Token", csrfToken);
            request.Headers.Add("Cookie", csrfCookie + "; " + originalRefreshCookie);
            return await client.SendAsync(request);
        }

        using var barrier = new Barrier(2);
        Task<HttpResponseMessage> CoordinatedRefreshAsync() => Task.Run(async () =>
        {
            if (!barrier.SignalAndWait(TimeSpan.FromSeconds(15)))
                throw new TimeoutException("The concurrent refresh participants did not arrive together.");
            return await SendRefreshAsync();
        });

        var first = CoordinatedRefreshAsync();
        var second = CoordinatedRefreshAsync();
        var responses = await Task.WhenAll(first, second);
        var statusCodes = responses.Select(response => (int)response.StatusCode).OrderBy(value => value).ToArray();
        Assert.Equal(new[] { 200, 401 }, statusCodes);
        foreach (var response in responses)
            response.Dispose();

        await using var dbScope = factory.Services.CreateAsyncScope();
        var db = dbScope.ServiceProvider.GetRequiredService<SocialWorldDbContext>();
        var session = await db.AuthSessions.SingleAsync(value => value.UserId == userId);
        Assert.NotNull(session.RevokedAtUtc);
        Assert.All(await db.RefreshTokens.Where(token => token.SessionId == session.Id).ToListAsync(), token => Assert.NotNull(token.RevokedAtUtc));
    }

    [Fact]
    public async Task Concurrent_registration_requests_enforce_normalized_email_uniqueness()
    {
        await using var factory = Factory();
        using var firstClient = factory.CreateHttpsClient();
        using var secondClient = factory.CreateHttpsClient();
        var suffix = Guid.NewGuid().ToString("N");
        var email = $"Race-{suffix}@EXAMPLE.TEST";
        const string password = "S0cialWorld!123";
        var firstRequest = new
        {
            displayName = "Registration Race One",
            username = "raceone_" + suffix[..19],
            email,
            password,
            confirmPassword = password
        };
        var secondRequest = new
        {
            displayName = "Registration Race Two",
            username = "racetwo_" + suffix[..19],
            email = email.ToLowerInvariant(),
            password,
            confirmPassword = password
        };

        var responses = await Task.WhenAll(
            firstClient.PostAsJsonAsync("/api/auth/register", firstRequest),
            secondClient.PostAsJsonAsync("/api/auth/register", secondRequest));
        var statusCodes = responses.Select(response => (int)response.StatusCode).OrderBy(value => value).ToArray();
        Assert.Equal(new[] { 201, 409 }, statusCodes);
        foreach (var response in responses)
            response.Dispose();

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SocialWorldDbContext>();
        Assert.Single(await db.Users.Where(user => user.NormalizedEmail == email.ToUpperInvariant()).ToListAsync());
    }

    [Fact]
    public async Task Logout_requires_csrf_and_revokes_the_current_session_and_refresh_family()
    {
        await using var factory = Factory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false,
            HandleCookies = false
        });
        var suffix = Guid.NewGuid().ToString("N");
        var username = "logout_" + suffix[..19];
        var email = $"{username}@example.test";
        var password = "S0cialWorld!123";

        using var registration = await client.PostAsJsonAsync("/api/auth/register", new
        {
            displayName = "Logout User",
            username,
            email,
            password,
            confirmPassword = password
        });
        Assert.Equal(HttpStatusCode.Created, registration.StatusCode);
        var registrationBody = await registration.Content.ReadFromJsonAsync<JsonElement>();
        var userId = registrationBody.GetProperty("id").GetGuid();
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await userManager.FindByIdAsync(userId.ToString());
            Assert.NotNull(user);
            user!.EmailConfirmed = true;
            Assert.True((await userManager.UpdateAsync(user)).Succeeded);
        }

        using var csrfResponse = await client.GetAsync("/api/auth/csrf");
        var csrfToken = (await csrfResponse.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString()!;
        var csrfCookie = CookiePair(csrfResponse, "__Host-sw_csrf");
        using var loginRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login");
        loginRequest.Content = JsonContent.Create(new { email, password });
        loginRequest.Headers.Add("Origin", "https://localhost:5173");
        loginRequest.Headers.Add("X-CSRF-Token", csrfToken);
        loginRequest.Headers.Add("Cookie", csrfCookie);
        using var loginResponse = await client.SendAsync(loginRequest);
        var loginBody = await loginResponse.Content.ReadFromJsonAsync<JsonElement>();
        var accessToken = loginBody.GetProperty("accessToken").GetString()!;
        var refreshCookie = CookiePair(loginResponse, "__Host-sw_refresh");

        using var missingCsrf = new HttpRequestMessage(HttpMethod.Post, "/api/auth/logout");
        missingCsrf.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        missingCsrf.Headers.Add("Origin", "https://localhost:5173");
        missingCsrf.Headers.Add("Cookie", refreshCookie);
        using var missingCsrfResponse = await client.SendAsync(missingCsrf);
        await AssertProblemAsync(missingCsrfResponse, 403);

        using var logout = new HttpRequestMessage(HttpMethod.Post, "/api/auth/logout");
        logout.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        logout.Headers.Add("Origin", "https://localhost:5173");
        logout.Headers.Add("X-CSRF-Token", csrfToken);
        logout.Headers.Add("Cookie", csrfCookie + "; " + refreshCookie);
        using var logoutResponse = await client.SendAsync(logout);
        Assert.Equal(HttpStatusCode.NoContent, logoutResponse.StatusCode);
        Assert.Contains(logoutResponse.Headers.GetValues("Set-Cookie"), value => value.StartsWith("__Host-sw_refresh=", StringComparison.Ordinal));
        Assert.Contains(logoutResponse.Headers.GetValues("Set-Cookie"), value => value.StartsWith("__Host-sw_csrf=", StringComparison.Ordinal));

        using var authenticated = ApiTestFactory.AuthorizedRequest(HttpMethod.Get, Probe + "/authenticated", accessToken);
        using var revokedResponse = await client.SendAsync(authenticated);
        await AssertProblemAsync(revokedResponse, 401);

        await using var dbScope = factory.Services.CreateAsyncScope();
        var db = dbScope.ServiceProvider.GetRequiredService<SocialWorldDbContext>();
        var session = await db.AuthSessions.SingleAsync(value => value.UserId == userId);
        Assert.NotNull(session.RevokedAtUtc);
        Assert.All(await db.RefreshTokens.Where(token => token.SessionId == session.Id).ToListAsync(), token => Assert.NotNull(token.RevokedAtUtc));
    }

    [Fact]
    public async Task Forgot_password_is_generic_and_writes_a_development_mail_only_for_existing_accounts()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        var suffix = Guid.NewGuid().ToString("N");
        var email = $"forgot_{suffix}@example.test";
        var password = "S0cialWorld!123";

        using var registration = await client.PostAsJsonAsync("/api/auth/register", new
        {
            displayName = "Forgot Password User",
            username = "forgot_" + suffix[..19],
            email,
            password,
            confirmPassword = password
        });
        Assert.Equal(HttpStatusCode.Created, registration.StatusCode);

        using var existing = await client.PostAsJsonAsync("/api/auth/forgot-password", new { email });
        Assert.Equal(HttpStatusCode.Accepted, existing.StatusCode);
        var existingBody = await existing.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(
            "If an account exists for that email address, password reset instructions have been sent.",
            existingBody.GetProperty("message").GetString());
        Assert.DoesNotContain(email, await existing.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);

        var sink = factory.Services.GetRequiredService<DevelopmentEmailSink>();
        // Registration now sends the account's email-verification message before
        // this password-recovery message. Select the purpose-specific mail while
        // preserving the assertion that the unknown request sends nothing.
        Assert.Collection(sink.Messages, _ => { }, _ => { });
        var message = Assert.Single(sink.Messages, value =>
            value.Subject.Contains("reset", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(email, message.To);
        Assert.Contains("reset", message.Subject, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("token=", message.TextBody, StringComparison.Ordinal);
        Assert.DoesNotContain("token=", factory.Logs.ReadAll(), StringComparison.OrdinalIgnoreCase);

        var unknownEmail = $"missing-{suffix}@example.test";
        using var unknown = await client.PostAsJsonAsync("/api/auth/forgot-password", new { email = unknownEmail });
        Assert.Equal(HttpStatusCode.Accepted, unknown.StatusCode);
        var unknownBody = await unknown.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(existingBody.GetProperty("message").GetString(), unknownBody.GetProperty("message").GetString());
        Assert.Collection(sink.Messages, _ => { }, _ => { });

        using var malformed = await client.PostAsJsonAsync("/api/auth/forgot-password", new { email = "not-an-email" });
        await AssertProblemAsync(malformed, 400);
    }

    [Fact]
    public async Task Registration_sends_verification_mail_and_resend_is_generic()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        var suffix = Guid.NewGuid().ToString("N");
        var username = "verify_" + suffix[..20];
        var email = $"{username}@example.test";
        const string password = "S0cialWorld!123";

        using var registration = await client.PostAsJsonAsync("/api/auth/register", new
        {
            displayName = "Verification Mail User",
            username,
            email,
            password,
            confirmPassword = password
        });
        Assert.Equal(HttpStatusCode.Created, registration.StatusCode);

        var sink = factory.Services.GetRequiredService<DevelopmentEmailSink>();
        var initial = Assert.Single(sink.Messages);
        Assert.Equal(email, initial.To);
        Assert.Contains("verify", initial.Subject, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("token=", initial.TextBody, StringComparison.Ordinal);

        using var wrongOrigin = new HttpRequestMessage(HttpMethod.Post, "/api/auth/send-verification-email")
        {
            Content = JsonContent.Create(new { email })
        };
        wrongOrigin.Headers.Add("Origin", "https://attacker.example.test");
        using var wrongOriginResponse = await client.SendAsync(wrongOrigin);
        await AssertProblemAsync(wrongOriginResponse, 403);
        Assert.Single(sink.Messages);

        using var resend = new HttpRequestMessage(HttpMethod.Post, "/api/auth/send-verification-email")
        {
            Content = JsonContent.Create(new { email })
        };
        resend.Headers.Add("Origin", "https://localhost:5173");
        using var resendResponse = await client.SendAsync(resend);
        Assert.Equal(HttpStatusCode.Accepted, resendResponse.StatusCode);
        var acknowledgement = await resendResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(
            "If an account exists for that email address, verification instructions have been sent.",
            acknowledgement.GetProperty("message").GetString());
        Assert.DoesNotContain(email, await resendResponse.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
        Assert.Collection(sink.Messages, _ => { }, _ => { });

        using var unknown = new HttpRequestMessage(HttpMethod.Post, "/api/auth/send-verification-email")
        {
            Content = JsonContent.Create(new { email = $"missing-{suffix}@example.test" })
        };
        unknown.Headers.Add("Origin", "https://localhost:5173");
        using var unknownResponse = await client.SendAsync(unknown);
        Assert.Equal(HttpStatusCode.Accepted, unknownResponse.StatusCode);
        var unknownAcknowledgement = await unknownResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(
            acknowledgement.GetProperty("message").GetString(),
            unknownAcknowledgement.GetProperty("message").GetString());
        Assert.Collection(sink.Messages, _ => { }, _ => { });

        using var malformed = await client.PostAsJsonAsync("/api/auth/send-verification-email", new { email = "not-an-email" });
        await AssertProblemAsync(malformed, 400);
    }

    [Fact]
    public async Task Verify_email_confirms_the_account_and_rejects_invalid_and_replayed_tokens()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        var suffix = Guid.NewGuid().ToString("N");
        var username = "confirm_" + suffix[..19];
        var email = $"{username}@example.test";
        const string password = "S0cialWorld!123";

        using var registration = await client.PostAsJsonAsync("/api/auth/register", new
        {
            displayName = "Email Confirmation User",
            username,
            email,
            password,
            confirmPassword = password
        });
        Assert.Equal(HttpStatusCode.Created, registration.StatusCode);
        var userId = (await registration.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var sink = factory.Services.GetRequiredService<DevelopmentEmailSink>();
        var message = Assert.Single(sink.Messages);
        var token = ExtractVerificationToken(message);
        Assert.False(string.IsNullOrWhiteSpace(token));

        using var invalid = new HttpRequestMessage(HttpMethod.Post, "/api/auth/verify-email")
        {
            Content = JsonContent.Create(new { email, token = token + "tampered" })
        };
        invalid.Headers.Add("Origin", "https://localhost:5173");
        using var invalidResponse = await client.SendAsync(invalid);
        await AssertProblemAsync(invalidResponse, 400);

        using var verify = new HttpRequestMessage(HttpMethod.Post, "/api/auth/verify-email")
        {
            Content = JsonContent.Create(new { email, token })
        };
        verify.Headers.Add("Origin", "https://localhost:5173");
        using var verifyResponse = await client.SendAsync(verify);
        Assert.Equal(HttpStatusCode.NoContent, verifyResponse.StatusCode);

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await userManager.FindByIdAsync(userId.ToString());
            Assert.NotNull(user);
            Assert.True(user!.EmailConfirmed);
        }

        using var login = await client.PostAsJsonAsync("/api/auth/login", new { email, password });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        using var resendConfirmed = new HttpRequestMessage(HttpMethod.Post, "/api/auth/send-verification-email")
        {
            Content = JsonContent.Create(new { email })
        };
        resendConfirmed.Headers.Add("Origin", "https://localhost:5173");
        using var resendConfirmedResponse = await client.SendAsync(resendConfirmed);
        Assert.Equal(HttpStatusCode.Accepted, resendConfirmedResponse.StatusCode);
        Assert.Single(sink.Messages);

        using var replay = new HttpRequestMessage(HttpMethod.Post, "/api/auth/verify-email")
        {
            Content = JsonContent.Create(new { email, token })
        };
        replay.Headers.Add("Origin", "https://localhost:5173");
        using var replayResponse = await client.SendAsync(replay);
        await AssertProblemAsync(replayResponse, 400);

        using var unknown = new HttpRequestMessage(HttpMethod.Post, "/api/auth/verify-email")
        {
            Content = JsonContent.Create(new
            {
                email = $"missing-{suffix}@example.test",
                token = "invalid"
            })
        };
        unknown.Headers.Add("Origin", "https://localhost:5173");
        using var unknownResponse = await client.SendAsync(unknown);
        await AssertProblemAsync(unknownResponse, 400);
    }

    [Fact]
    public async Task Reset_password_accepts_the_identity_token_once_and_revokes_existing_sessions()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        var suffix = Guid.NewGuid().ToString("N");
        var username = "reset_" + suffix[..20];
        var email = $"{username}@example.test";
        var oldPassword = "S0cialWorld!123";
        var newPassword = "N3wSocialWorld!456";

        using var registration = await client.PostAsJsonAsync("/api/auth/register", new
        {
            displayName = "Reset Password User",
            username,
            email,
            password = oldPassword,
            confirmPassword = oldPassword
        });
        Assert.Equal(HttpStatusCode.Created, registration.StatusCode);
        var userId = (await registration.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await userManager.FindByIdAsync(userId.ToString());
            Assert.NotNull(user);
            user!.EmailConfirmed = true;
            Assert.True((await userManager.UpdateAsync(user)).Succeeded);
        }

        using var login = await client.PostAsJsonAsync("/api/auth/login", new { email, password = oldPassword });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var accessToken = (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString()!;
        var originalSessionId = Guid.Parse(new JwtSecurityTokenHandler().ReadJwtToken(accessToken).Claims
            .Single(claim => claim.Type == "sid").Value);

        string resetToken;
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await userManager.FindByIdAsync(userId.ToString());
            Assert.NotNull(user);
            resetToken = await userManager.GeneratePasswordResetTokenAsync(user!);
        }

        using var reset = await client.PostAsJsonAsync("/api/auth/reset-password", new
        {
            email,
            token = resetToken,
            newPassword,
            confirmPassword = newPassword
        });
        Assert.Equal(HttpStatusCode.NoContent, reset.StatusCode);

        using var authenticated = ApiTestFactory.AuthorizedRequest(HttpMethod.Get, Probe + "/authenticated", accessToken);
        using var revoked = await client.SendAsync(authenticated);
        await AssertProblemAsync(revoked, 401);

        using var oldLogin = await client.PostAsJsonAsync("/api/auth/login", new { email, password = oldPassword });
        await AssertProblemAsync(oldLogin, 401);
        using var newLogin = await client.PostAsJsonAsync("/api/auth/login", new { email, password = newPassword });
        Assert.Equal(HttpStatusCode.OK, newLogin.StatusCode);
        var newAccessToken = (await newLogin.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString()!;
        var newSessionId = Guid.Parse(new JwtSecurityTokenHandler().ReadJwtToken(newAccessToken).Claims
            .Single(claim => claim.Type == "sid").Value);
        Assert.NotEqual(originalSessionId, newSessionId);

        using var replay = await client.PostAsJsonAsync("/api/auth/reset-password", new
        {
            email,
            token = resetToken,
            newPassword = "A1notherSocialWorld!789",
            confirmPassword = "A1notherSocialWorld!789"
        });
        await AssertProblemAsync(replay, 400);

        await using var dbScope = factory.Services.CreateAsyncScope();
        var db = dbScope.ServiceProvider.GetRequiredService<SocialWorldDbContext>();
        var sessions = await db.AuthSessions.Where(session => session.UserId == userId).ToListAsync();
        Assert.NotNull(Assert.Single(sessions, session => session.Id == originalSessionId).RevokedAtUtc);
        Assert.Null(Assert.Single(sessions, session => session.Id == newSessionId).RevokedAtUtc);
        var originalRefreshTokens = await db.RefreshTokens.Where(token => token.SessionId == originalSessionId).ToListAsync();
        Assert.NotEmpty(originalRefreshTokens);
        Assert.All(originalRefreshTokens, token => Assert.NotNull(token.RevokedAtUtc));
        Assert.Null(Assert.Single(await db.RefreshTokens.Where(token => token.SessionId == newSessionId).ToListAsync()).RevokedAtUtc);
        using var newAuthenticated = ApiTestFactory.AuthorizedRequest(HttpMethod.Get, Probe + "/authenticated", newAccessToken);
        using var active = await client.SendAsync(newAuthenticated);
        Assert.Equal(HttpStatusCode.OK, active.StatusCode);
    }

    [Fact]
    public async Task Change_password_requires_the_current_password_and_revokes_all_sessions()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        var suffix = Guid.NewGuid().ToString("N");
        var username = "change_" + suffix[..20];
        var email = $"{username}@example.test";
        var oldPassword = "S0cialWorld!123";
        var newPassword = "N3wSocialWorld!456";

        using var registration = await client.PostAsJsonAsync("/api/auth/register", new
        {
            displayName = "Change Password User",
            username,
            email,
            password = oldPassword,
            confirmPassword = oldPassword
        });
        Assert.Equal(HttpStatusCode.Created, registration.StatusCode);
        var userId = (await registration.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await userManager.FindByIdAsync(userId.ToString());
            Assert.NotNull(user);
            user!.EmailConfirmed = true;
            Assert.True((await userManager.UpdateAsync(user)).Succeeded);
        }

        using var firstLogin = await client.PostAsJsonAsync("/api/auth/login", new { email, password = oldPassword });
        var firstToken = (await firstLogin.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString()!;
        using var secondLogin = await client.PostAsJsonAsync("/api/auth/login", new { email, password = oldPassword });
        var secondToken = (await secondLogin.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString()!;

        using var change = ApiTestFactory.AuthorizedRequest(HttpMethod.Post, "/api/auth/change-password", firstToken);
        change.Content = JsonContent.Create(new
        {
            currentPassword = oldPassword,
            newPassword,
            confirmPassword = newPassword
        });
        using var changeResponse = await client.SendAsync(change);
        Assert.Equal(HttpStatusCode.NoContent, changeResponse.StatusCode);

        foreach (var token in new[] { firstToken, secondToken })
        {
            using var authenticated = ApiTestFactory.AuthorizedRequest(HttpMethod.Get, Probe + "/authenticated", token);
            using var revoked = await client.SendAsync(authenticated);
            await AssertProblemAsync(revoked, 401);
        }

        await using (var dbScope = factory.Services.CreateAsyncScope())
        {
            var db = dbScope.ServiceProvider.GetRequiredService<SocialWorldDbContext>();
            Assert.All(await db.AuthSessions.Where(session => session.UserId == userId).ToListAsync(), session => Assert.NotNull(session.RevokedAtUtc));
        }

        using var oldLogin = await client.PostAsJsonAsync("/api/auth/login", new { email, password = oldPassword });
        await AssertProblemAsync(oldLogin, 401);
        using var newLogin = await client.PostAsJsonAsync("/api/auth/login", new { email, password = newPassword });
        Assert.Equal(HttpStatusCode.OK, newLogin.StatusCode);

        using var wrongCurrent = ApiTestFactory.AuthorizedRequest(HttpMethod.Post, "/api/auth/change-password",
            (await newLogin.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString());
        wrongCurrent.Content = JsonContent.Create(new
        {
            currentPassword = oldPassword,
            newPassword = "A1notherSocialWorld!789",
            confirmPassword = "A1notherSocialWorld!789"
        });
        await AssertProblemAsync(await client.SendAsync(wrongCurrent), 400);
    }

    [Fact]
    public async Task Current_account_requires_a_live_session_and_returns_the_signed_in_profile()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        var (userId, email, accessToken) = await RegisterAndSignInAsync(factory, client, "me");

        using var anonymous = await client.GetAsync("/api/auth/me");
        await AssertProblemAsync(anonymous, 401);

        using var current = ApiTestFactory.AuthorizedRequest(HttpMethod.Get, "/api/auth/me", accessToken);
        using var response = await client.SendAsync(current);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var account = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(userId, account.GetProperty("id").GetGuid());
        Assert.Equal(email, account.GetProperty("email").GetString());
        Assert.Equal("User", account.GetProperty("role").GetString());
        Assert.False(account.TryGetProperty("passwordHash", out _));
    }

    [Fact]
    public async Task Live_session_rejects_unknown_expired_suspended_and_stale_role_tokens()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        using var unknownSession = ApiTestFactory.AuthorizedRequest(
            HttpMethod.Get, Probe + "/authenticated", ApiTestFactory.Token(sessionId: Guid.NewGuid().ToString()));
        using var unknownResponse = await client.SendAsync(unknownSession);
        await AssertProblemAsync(unknownResponse, 401);

        var (userId, _, accessToken) = await RegisterAndSignInAsync(factory, client, "live");
        using var active = ApiTestFactory.AuthorizedRequest(HttpMethod.Get, Probe + "/authenticated", accessToken);
        using var activeResponse = await client.SendAsync(active);
        Assert.Equal(HttpStatusCode.OK, activeResponse.StatusCode);

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SocialWorldDbContext>();
            var session = await db.AuthSessions.SingleAsync(value => value.UserId == userId);
            session.CreatedAtUtc = DateTime.UtcNow.AddMinutes(-2);
            session.AbsoluteExpiresAtUtc = DateTime.UtcNow.AddMinutes(-1);
            await db.SaveChangesAsync();
        }

        using var expired = ApiTestFactory.AuthorizedRequest(HttpMethod.Get, Probe + "/authenticated", accessToken);
        using var expiredResponse = await client.SendAsync(expired);
        await AssertProblemAsync(expiredResponse, 401);

        var (suspendedUserId, _, suspendedToken) = await RegisterAndSignInAsync(factory, client, "susp");
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SocialWorldDbContext>();
            var user = await db.Users.SingleAsync(value => value.Id == suspendedUserId);
            user.IsSuspended = true;
            await db.SaveChangesAsync();
        }

        using var suspended = ApiTestFactory.AuthorizedRequest(HttpMethod.Get, Probe + "/authenticated", suspendedToken);
        using var suspendedResponse = await client.SendAsync(suspended);
        await AssertProblemAsync(suspendedResponse, 401);
        using var suspendedAccount = ApiTestFactory.AuthorizedRequest(HttpMethod.Get, "/api/auth/me", suspendedToken);
        using var suspendedAccountResponse = await client.SendAsync(suspendedAccount);
        await AssertProblemAsync(suspendedAccountResponse, 401);

        var (roleUserId, _, roleToken) = await RegisterAndSignInAsync(factory, client, "role");
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await userManager.FindByIdAsync(roleUserId.ToString());
            Assert.NotNull(user);
            Assert.True((await userManager.RemoveFromRoleAsync(user!, SystemRoles.User)).Succeeded);
            Assert.True((await userManager.AddToRoleAsync(user, SystemRoles.Moderator)).Succeeded);
        }

        using var staleRole = ApiTestFactory.AuthorizedRequest(HttpMethod.Get, Probe + "/authenticated", roleToken);
        using var staleRoleResponse = await client.SendAsync(staleRole);
        await AssertProblemAsync(staleRoleResponse, 401);
    }

    private async Task<(Guid UserId, string Email, string AccessToken)> RegisterAndSignInAsync(
        ApiTestFactory factory, HttpClient client, string prefix)
    {
        var suffix = Guid.NewGuid().ToString("N");
        var username = prefix + "_" + suffix[..12];
        var email = $"{username}@example.test";
        const string password = "S0cialWorld!123";
        using var registration = await client.PostAsJsonAsync("/api/auth/register", new
        {
            displayName = "Session User",
            username,
            email,
            password,
            confirmPassword = password
        });
        Assert.Equal(HttpStatusCode.Created, registration.StatusCode);
        var registrationBody = await registration.Content.ReadFromJsonAsync<JsonElement>();
        var userId = registrationBody.GetProperty("id").GetGuid();
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await userManager.FindByIdAsync(userId.ToString());
            Assert.NotNull(user);
            user!.EmailConfirmed = true;
            Assert.True((await userManager.UpdateAsync(user)).Succeeded);
        }

        using var login = await client.PostAsJsonAsync("/api/auth/login", new { email, password });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var body = await login.Content.ReadFromJsonAsync<JsonElement>();
        return (userId, email, body.GetProperty("accessToken").GetString()!);
    }

    [Fact]
    public async Task Runtime_identity_stores_match_the_existing_migration_without_schema_writes()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SocialWorldDbContext>();
        var identity = scope.ServiceProvider.GetRequiredService<IOptions<IdentityOptions>>().Value;
        Assert.Equal(IdentitySchemaVersions.Version1, identity.Stores.SchemaVersion);
        Assert.Equal(128, identity.Stores.MaxLengthForKeys);
        Assert.True(identity.User.RequireUniqueEmail);
        Assert.Equal(12, identity.Password.RequiredLength);
        Assert.True(identity.Password.RequireDigit);
        Assert.True(identity.Password.RequireLowercase);
        Assert.True(identity.Password.RequireUppercase);
        Assert.True(identity.Password.RequireNonAlphanumeric);
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>());
        Assert.Equal(36, db.Model.GetEntityTypes().Count());
        Assert.False(db.Database.HasPendingModelChanges());
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
    }

    private static async Task<JsonElement> AssertProblemAsync(HttpResponseMessage response, int status)
    {
        Assert.Equal(status, (int)response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(status, body.GetProperty("status").GetInt32());
        Assert.Equal(response.Headers.GetValues("X-Correlation-ID").Single(), body.GetProperty("traceId").GetString());
        Assert.DoesNotContain("?", body.GetProperty("instance").GetString()!);
        return body;
    }

    private static string ExtractVerificationToken(EmailMessage message)
    {
        var url = message.TextBody
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Single(value => value.Contains("verify-email?", StringComparison.OrdinalIgnoreCase));
        var encodedToken = url
            .Split("token=", 2, StringSplitOptions.None)
            .Last();
        return Uri.UnescapeDataString(encodedToken);
    }

    private static string CookiePair(HttpResponseMessage response, string name)
    {
        var value = response.Headers.GetValues("Set-Cookie")
            .Single(cookie => cookie.StartsWith(name + "=", StringComparison.Ordinal));
        return value[..value.IndexOf(';')];
    }
}
