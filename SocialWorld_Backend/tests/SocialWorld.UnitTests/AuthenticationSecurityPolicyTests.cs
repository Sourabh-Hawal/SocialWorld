using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SocialWorld.Api.Accounts;
using SocialWorld.Api.Configuration;
using SocialWorld.Infrastructure;
using Xunit;

namespace SocialWorld.UnitTests;

public sealed class AuthenticationSecurityPolicyTests
{
    [Fact]
    public void Csrf_tokens_are_32_byte_url_safe_values_and_are_not_reused()
    {
        var service = new AuthenticationTokenService(null!, null!, Options.Create(new JwtSettings()), TimeProvider.System);

        var first = service.CreateCsrfToken();
        var second = service.CreateCsrfToken();

        Assert.Equal(43, first.Length);
        Assert.Matches(new Regex("^[A-Za-z0-9_-]+$", RegexOptions.CultureInvariant), first);
        Assert.NotEqual(first, second);
    }

    [Fact]
    public void Refresh_cookie_is_secure_http_only_strict_and_root_scoped()
    {
        var expires = DateTime.UtcNow.AddMinutes(5);

        var options = AuthenticationTokenService.RefreshCookieOptions(expires);

        Assert.True(options.Secure);
        Assert.True(options.HttpOnly);
        Assert.Equal(SameSiteMode.Strict, options.SameSite);
        Assert.Equal("/", options.Path);
        Assert.Equal(new DateTimeOffset(expires), options.Expires);
    }

    [Fact]
    public void Csrf_cookie_is_secure_script_readable_strict_and_root_scoped()
    {
        var options = AuthenticationTokenService.CsrfCookieOptions();

        Assert.True(options.Secure);
        Assert.False(options.HttpOnly);
        Assert.True(options.IsEssential);
        Assert.Equal(SameSiteMode.Strict, options.SameSite);
        Assert.Equal("/", options.Path);
        Assert.Null(options.Expires);
    }

    [Theory]
    [InlineData(32, true)]
    [InlineData(31, false)]
    [InlineData(64, true)]
    public void Jwt_signing_key_must_decode_to_at_least_32_bytes(int byteCount, bool expected)
    {
        var settings = new JwtSettings
        {
            SigningKey = Convert.ToBase64String(new byte[byteCount])
        };

        Assert.Equal(expected, JwtSettings.HasStrongKey(settings));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-base64")]
    [InlineData("YWJjZA==")]
    public void Jwt_signing_key_rejects_missing_malformed_or_short_values(string signingKey)
    {
        Assert.False(JwtSettings.HasStrongKey(new JwtSettings { SigningKey = signingKey }));
    }

    [Fact]
    public void Cors_policy_accepts_exact_http_origins()
    {
        Assert.True(CorsSettings.HasExactOrigins(new CorsSettings
        {
            AllowedOrigins = ["https://localhost:5173", "http://localhost:3000"]
        }));
    }

    [Theory]
    [InlineData("https://localhost:5173/")]
    [InlineData("https://localhost:5173/app")]
    [InlineData("https://*.example.test")]
    [InlineData("https://user:pass@example.test")]
    [InlineData("file:///tmp/app")]
    public void Cors_policy_rejects_non_exact_origins(string origin)
    {
        Assert.False(CorsSettings.HasExactOrigins(new CorsSettings { AllowedOrigins = [origin] }));
    }

    [Fact]
    public void Identity_defaults_keep_confirmed_email_and_five_attempt_lockout_security()
    {
        var services = new ServiceCollection();
        services.AddInfrastructure(
            "Server=(localdb)\\MSSQLLocalDB;Database=SocialWorldDb;Integrated Security=true;Encrypt=true;TrustServerCertificate=true");
        using var provider = services.BuildServiceProvider();
        var identity = provider.GetRequiredService<IOptions<IdentityOptions>>().Value;

        Assert.True(identity.SignIn.RequireConfirmedEmail);
        Assert.Equal(5, identity.Lockout.MaxFailedAccessAttempts);
        Assert.Equal(TimeSpan.FromMinutes(15), identity.Lockout.DefaultLockoutTimeSpan);
        Assert.True(identity.Lockout.AllowedForNewUsers);
        Assert.Equal(12, identity.Password.RequiredLength);
        Assert.Equal(1, identity.Password.RequiredUniqueChars);
        Assert.True(identity.Password.RequireDigit);
        Assert.True(identity.Password.RequireLowercase);
        Assert.True(identity.Password.RequireUppercase);
        Assert.True(identity.Password.RequireNonAlphanumeric);
        Assert.Equal(128, identity.Stores.MaxLengthForKeys);
    }
}
