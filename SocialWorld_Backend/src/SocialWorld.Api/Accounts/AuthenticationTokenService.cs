using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using SocialWorld.Api.Configuration;
using SocialWorld.Infrastructure.Identity;
using SocialWorld.Infrastructure.Persistence;
using SocialWorld.Infrastructure.Persistence.Authentication;

namespace SocialWorld.Api.Accounts;

public sealed class AuthenticationTokenService(
    SocialWorldDbContext db,
    UserManager<ApplicationUser> userManager,
    IOptions<JwtSettings> jwtSettings,
    TimeProvider timeProvider)
{
    public const string RefreshCookieName = "__Host-sw_refresh";
    public const string CsrfCookieName = "__Host-sw_csrf";
    public const string CsrfHeaderName = "X-CSRF-Token";
    private static readonly TimeSpan AccessTokenLifetime = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan RefreshRollingLifetime = TimeSpan.FromDays(7);
    private static readonly TimeSpan RefreshAbsoluteLifetime = TimeSpan.FromDays(30);

    public string CreateCsrfToken()
        => Base64Url(RandomNumberGenerator.GetBytes(32));

    public async Task<TokenBundle> IssueAsync(ApplicationUser user, CancellationToken cancellationToken)
    {
        var now = UtcNow();
        var roles = await userManager.GetRolesAsync(user);
        var role = roles.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(role))
            throw new InvalidOperationException("Authenticated users must have a role.");

        var session = new AuthSession
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            CreatedAtUtc = now,
            AbsoluteExpiresAtUtc = now.Add(RefreshAbsoluteLifetime),
            User = user
        };
        var familyId = Guid.NewGuid();
        var rawRefreshToken = CreateRefreshToken();
        var refresh = NewRefreshToken(session, familyId, rawRefreshToken, now, session.AbsoluteExpiresAtUtc);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        db.AuthSessions.Add(session);
        db.RefreshTokens.Add(refresh);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var accessExpiresAtUtc = AccessExpiresAt(now, session.AbsoluteExpiresAtUtc);
        return new TokenBundle(
            CreateAccessToken(user, session.Id, role, now, session.AbsoluteExpiresAtUtc),
            accessExpiresAtUtc,
            CreateAccountSummary(user, role),
            rawRefreshToken);
    }

    public async Task<TokenBundle?> RotateAsync(string rawRefreshToken, CancellationToken cancellationToken)
    {
        var now = UtcNow();
        byte[] hash;
        try
        {
            hash = Hash(rawRefreshToken);
        }
        catch (FormatException)
        {
            return null;
        }
        TokenBundle? issued = null;
        var raced = false;
        await using (var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.ReadCommitted, cancellationToken))
        {
        var current = await db.RefreshTokens
            .Include(token => token.Session)
            .ThenInclude(session => session.User)
            .SingleOrDefaultAsync(token => token.TokenHash == hash, cancellationToken);
        if (current is null)
            return null;

        if (current.UsedAtUtc is not null || current.ReplacedById is not null)
        {
            await RevokeFamilyAsync(current, now, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return null;
        }

        if (current.RevokedAtUtc is not null
            || current.ExpiresAtUtc <= now
            || current.Session.RevokedAtUtc is not null
            || current.Session.AbsoluteExpiresAtUtc <= now
            || current.Session.User.IsSuspended
            || !current.Session.User.EmailConfirmed)
            return null;

        var roles = await userManager.GetRolesAsync(current.Session.User);
        var role = roles.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(role))
            return null;

        var successorRawToken = CreateRefreshToken();
        var successor = NewRefreshToken(
            current.Session,
            current.FamilyId,
            successorRawToken,
            now,
            current.Session.AbsoluteExpiresAtUtc);
        var claimed = await db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE dbo.RefreshTokens
            SET UsedAtUtc = {now}
            WHERE Id = {current.Id}
              AND UsedAtUtc IS NULL
              AND ReplacedById IS NULL
            """, cancellationToken);

        if (claimed == 1)
        {
            try
            {
                await db.Entry(current).ReloadAsync(cancellationToken);
                current.ReplacedBy = successor;
                current.ReplacedById = successor.Id;
                db.RefreshTokens.Add(successor);
                await db.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                var accessExpiresAtUtc = AccessExpiresAt(now, current.Session.AbsoluteExpiresAtUtc);
                issued = new TokenBundle(
                    CreateAccessToken(current.Session.User, current.Session.Id, role, now, current.Session.AbsoluteExpiresAtUtc),
                    accessExpiresAtUtc,
                    CreateAccountSummary(current.Session.User, role),
                    successorRawToken);
            }
            catch (Exception exception) when (IsRefreshRace(exception))
            {
                raced = true;
            }
        }
        else
        {
            raced = true;
        }
        }

        if (raced)
        {
            db.ChangeTracker.Clear();
            return await RevokeIfConsumedAsync(hash, cancellationToken);
        }

        return issued;
    }

    public async Task<bool> RevokeSessionAsync(Guid sessionId, CancellationToken cancellationToken)
    {
        var session = await db.AuthSessions
            .SingleOrDefaultAsync(value => value.Id == sessionId, cancellationToken);
        if (session is null)
            return false;

        var now = UtcNow();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        session.RevokedAtUtc ??= now;
        var tokens = await db.RefreshTokens
            .Where(token => token.SessionId == sessionId && token.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);
        foreach (var token in tokens)
            token.RevokedAtUtc = now;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<int> RevokeAllSessionsAsync(Guid userId, CancellationToken cancellationToken)
    {
        var now = UtcNow();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var sessions = await db.AuthSessions
            .Where(session => session.UserId == userId && session.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);
        if (sessions.Count == 0)
        {
            await transaction.CommitAsync(cancellationToken);
            return 0;
        }

        var sessionIds = sessions.Select(session => session.Id).ToArray();
        foreach (var session in sessions)
            session.RevokedAtUtc = now;
        var tokens = await db.RefreshTokens
            .Where(token => sessionIds.Contains(token.SessionId) && token.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);
        foreach (var token in tokens)
            token.RevokedAtUtc = now;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return sessions.Count;
    }

    public static CookieOptions RefreshCookieOptions(DateTime expiresAtUtc)
        => new()
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = "/",
            Expires = new DateTimeOffset(expiresAtUtc)
        };

    public static CookieOptions CsrfCookieOptions()
        => new()
        {
            HttpOnly = false,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = "/",
            IsEssential = true
        };

    private async Task<TokenBundle?> RevokeIfConsumedAsync(byte[] hash, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, cancellationToken);
        var current = await db.RefreshTokens
            .Include(token => token.Session)
            .ThenInclude(session => session.User)
            .SingleOrDefaultAsync(token => token.TokenHash == hash, cancellationToken);
        if (current is not null && (current.UsedAtUtc is not null || current.ReplacedById is not null))
        {
            await RevokeFamilyAsync(current, UtcNow(), cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        return null;
    }

    private static bool IsRefreshRace(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is DbUpdateException)
                return true;
            if (current is SqlException sql && sql.Number is 1205 or 3960 or 2601 or 2627)
                return true;
        }

        return false;
    }

    private async Task RevokeFamilyAsync(RefreshToken current, DateTime now, CancellationToken cancellationToken)
    {
        current.Session.RevokedAtUtc ??= now;
        var familyTokens = await db.RefreshTokens
            .Where(token => token.FamilyId == current.FamilyId && token.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);
        foreach (var token in familyTokens)
            token.RevokedAtUtc = now;
        await db.SaveChangesAsync(cancellationToken);
    }

    private RefreshToken NewRefreshToken(
        AuthSession session,
        Guid familyId,
        string rawToken,
        DateTime now,
        DateTime absoluteExpiresAtUtc)
        => new()
        {
            Id = Guid.NewGuid(),
            SessionId = session.Id,
            Session = session,
            TokenHash = Hash(rawToken),
            FamilyId = familyId,
            CreatedAtUtc = now,
            ExpiresAtUtc = Min(now.Add(RefreshRollingLifetime), absoluteExpiresAtUtc)
        };

    private string CreateAccessToken(
        ApplicationUser user,
        Guid sessionId,
        string role,
        DateTime issuedAtUtc,
        DateTime sessionExpiresAtUtc)
    {
        var expiresAtUtc = Min(issuedAtUtc.Add(AccessTokenLifetime), sessionExpiresAtUtc);
        var settings = jwtSettings.Value;
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Sid, sessionId.ToString()),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new Claim("role", role)
        };
        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Convert.FromBase64String(settings.SigningKey)),
            SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: settings.Issuer,
            audience: settings.Audience,
            claims: claims,
            notBefore: issuedAtUtc,
            expires: expiresAtUtc,
            signingCredentials: credentials);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static AccountSummary CreateAccountSummary(ApplicationUser user, string role)
        => new(user.Id, user.UserName!, user.Email!, user.DisplayName, user.EmailConfirmed, role);

    private DateTime UtcNow()
        => timeProvider.GetUtcNow().UtcDateTime;

    private static string CreateRefreshToken()
        => Base64Url(RandomNumberGenerator.GetBytes(32));

    private static byte[] Hash(string rawToken)
        => SHA256.HashData(Convert.FromBase64String(PadBase64(rawToken)));

    private static string Base64Url(byte[] bytes)
        => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static string PadBase64(string value)
    {
        var normalized = value.Replace('-', '+').Replace('_', '/');
        return normalized.PadRight(normalized.Length + (4 - normalized.Length % 4) % 4, '=');
    }

    private static DateTime Min(DateTime left, DateTime right)
        => left <= right ? left : right;

    private static DateTime AccessExpiresAt(DateTime now, DateTime sessionExpiresAtUtc)
        => Min(now.Add(AccessTokenLifetime), sessionExpiresAtUtc);

    public sealed record TokenBundle(
        string AccessToken,
        DateTime ExpiresAtUtc,
        AccountSummary Account,
        string RefreshToken);
}
