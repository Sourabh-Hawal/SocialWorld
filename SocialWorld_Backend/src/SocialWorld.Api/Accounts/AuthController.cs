using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Data.SqlClient;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SocialWorld.Application.Common.Email;
using SocialWorld.Application.Profiles;
using SocialWorld.Api.Configuration;
using SocialWorld.Domain.Accounts;
using SocialWorld.Infrastructure.Identity;

namespace SocialWorld.Api.Accounts;

[ApiController]
[Route("api/auth")]
[EnableRateLimiting("auth")]
public sealed class AuthController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    AuthenticationTokenService tokenService,
    IOptions<CorsSettings> corsSettings,
    ILogger<AuthController> logger,
    IEmailSender emailSender,
    IConfiguration configuration,
    IOptions<IdentityOptions> identityOptions,
    IUserProfileProvisioner profiles) : ControllerBase
{
    [HttpGet("csrf")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(CsrfTokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public IActionResult Csrf()
    {
        if (!HasAllowedOrigin())
            return CsrfFailure();

        var token = tokenService.CreateCsrfToken();
        Response.Cookies.Append(
            AuthenticationTokenService.CsrfCookieName,
            token,
            AuthenticationTokenService.CsrfCookieOptions());
        return Ok(new CsrfTokenResponse(token));
    }

    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AccountSummary), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Register(RegistrationRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = request.Username.Trim(),
            Email = request.Email.Trim(),
            DisplayName = request.DisplayName.Trim(),
            CreatedAtUtc = DateTime.UtcNow,
            EmailConfirmed = false,
            IsSuspended = false,
            LockoutEnabled = true
        };

        IdentityResult createResult;
        try
        {
            createResult = await userManager.CreateAsync(user, request.Password);
        }
        catch (DbUpdateException exception) when (IsDuplicateAccount(exception))
        {
            return AccountConflict();
        }

        if (!createResult.Succeeded)
        {
            if (createResult.Errors.Any(error =>
                    error.Code is "DuplicateUserName" or "DuplicateEmail"))
            {
                return AccountConflict();
            }

            var errors = createResult.Errors
                .GroupBy(error => error.Code, StringComparer.Ordinal)
                .ToDictionary(group => group.Key, group => group.Select(error => error.Description).ToArray(), StringComparer.Ordinal);
            var validation = new ValidationProblemDetails(errors)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Validation failed",
                Type = "about:blank",
                Detail = "One or more supplied values are invalid."
            };
            validation.Extensions["traceId"] = HttpContext.TraceIdentifier;
            return BadRequest(validation);
        }

        var roleResult = await userManager.AddToRoleAsync(user, SystemRoles.User);
        if (!roleResult.Succeeded)
        {
            var cleanupResult = await userManager.DeleteAsync(user);
            if (!cleanupResult.Succeeded)
            {
                logger.LogError("Registration cleanup failed for user {UserId}; correlation {CorrelationId}",
                    user.Id, HttpContext.TraceIdentifier);
            }

            logger.LogError("Default role assignment failed for user {UserId}; correlation {CorrelationId}",
                user.Id, HttpContext.TraceIdentifier);
            return Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Account could not be created.",
                detail: "The account service could not finish the registration.");
        }

        try
        {
            await profiles.CreateEmptyAsync(user.Id, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(
                "Empty profile creation failed for user {UserId}; correlation {CorrelationId}; errorType {ErrorType}",
                user.Id, HttpContext.TraceIdentifier, exception.GetType().Name);
            try
            {
                await profiles.DeleteIfExistsAsync(user.Id, cancellationToken);
            }
            catch (Exception cleanupException) when (cleanupException is not OperationCanceledException)
            {
                logger.LogError(
                    "Profile cleanup failed for user {UserId}; correlation {CorrelationId}; errorType {ErrorType}",
                    user.Id, HttpContext.TraceIdentifier, cleanupException.GetType().Name);
            }

            var profileCleanup = await userManager.DeleteAsync(user);
            if (!profileCleanup.Succeeded)
            {
                logger.LogError("Registration cleanup failed for user {UserId}; correlation {CorrelationId}",
                    user.Id, HttpContext.TraceIdentifier);
            }

            return Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Account could not be created.",
                detail: "The account service could not finish the registration.");
        }

        await TrySendVerificationEmailAsync(user, cancellationToken);

        var summary = new AccountSummary(
            user.Id,
            user.UserName!,
            user.Email!,
            user.DisplayName,
            user.EmailConfirmed,
            SystemRoles.User);
        return StatusCode(StatusCodes.Status201Created, summary);
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!HasAllowedOrigin() || (Request.Headers.Origin.Count > 0 && !HasValidCsrf()))
            return CsrfFailure();

        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null
            || user.IsSuspended
            || (identityOptions.Value.SignIn.RequireConfirmedEmail && !user.EmailConfirmed)
            || await userManager.IsLockedOutAsync(user))
            return InvalidCredentials();

        var signInResult = await signInManager.CheckPasswordSignInAsync(
            user,
            request.Password,
            lockoutOnFailure: true);
        if (!signInResult.Succeeded)
            return InvalidCredentials();

        var roles = await userManager.GetRolesAsync(user);
        var role = roles.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(role))
        {
            logger.LogError("Authenticated user {UserId} has no assigned role; correlation {CorrelationId}",
                user.Id, HttpContext.TraceIdentifier);
            return Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Account could not be loaded.",
                detail: "The account service could not load the account role.");
        }

        try
        {
            var issued = await tokenService.IssueAsync(user, cancellationToken);
            WriteRefreshCookie(issued);
            return Ok(new AuthResponse(issued.AccessToken, issued.ExpiresAtUtc, issued.Account));
        }
        catch (Exception exception) when (exception is InvalidOperationException or DbUpdateException)
        {
            logger.LogError(exception, "Login token issuance failed for user {UserId}; correlation {CorrelationId}",
                user.Id, HttpContext.TraceIdentifier);
            return Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Login could not be completed.",
                detail: "The account service could not create a secure session.");
        }
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Refresh(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!HasAllowedOrigin() || !HasValidCsrf())
            return CsrfFailure();
        if (!Request.Cookies.TryGetValue(AuthenticationTokenService.RefreshCookieName, out var rawRefreshToken)
            || string.IsNullOrWhiteSpace(rawRefreshToken))
            return InvalidCredentials();

        var issued = await tokenService.RotateAsync(rawRefreshToken, cancellationToken);
        if (issued is null)
            return InvalidCredentials();

        WriteRefreshCookie(issued);
        return Ok(new AuthResponse(issued.AccessToken, issued.ExpiresAtUtc, issued.Account));
    }

    [HttpGet("me")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [ProducesResponseType(typeof(AccountSummary), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Me(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!Guid.TryParse(User.FindFirst("sub")?.Value, out var userId))
            return InvalidCredentials();

        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null || user.IsSuspended)
            return InvalidCredentials();

        var roles = await userManager.GetRolesAsync(user);
        var role = roles.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(role))
        {
            logger.LogError("Authenticated user {UserId} has no assigned role; correlation {CorrelationId}",
                user.Id, HttpContext.TraceIdentifier);
            return Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Account could not be loaded.",
                detail: "The account service could not load the account role.");
        }

        return Ok(new AccountSummary(user.Id, user.UserName!, user.Email!, user.DisplayName, user.EmailConfirmed, role));
    }

    [HttpPost("logout")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!HasAllowedOrigin() || !HasValidCsrf())
            return CsrfFailure();
        if (!Guid.TryParse(User.FindFirst("sid")?.Value, out var sessionId))
            return InvalidCredentials();

        await tokenService.RevokeSessionAsync(sessionId, cancellationToken);
        DeleteCookie(AuthenticationTokenService.RefreshCookieName, httpOnly: true);
        DeleteCookie(AuthenticationTokenService.CsrfCookieName, httpOnly: false);
        return NoContent();
    }

    [HttpPost("forgot-password")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PasswordRecoveryAcknowledgement), StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> ForgotPassword(EmailRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!HasAllowedOrigin())
            return CsrfFailure();

        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is not null && !user.IsSuspended)
        {
            try
            {
                var token = await userManager.GeneratePasswordResetTokenAsync(user);
                var resetUrl = BuildResetUrl(user.Email!, token);
                await emailSender.SendAsync(
                    new EmailMessage(
                        user.Email!,
                        "Reset your SocialWorld password",
                        $"Use this link to reset your SocialWorld password:\n\n{resetUrl}\n\nThis link expires in one hour."),
                    cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogError(
                    "Password reset message delivery failed for user {UserId}; correlation {CorrelationId}; errorType {ErrorType}",
                    user.Id, HttpContext.TraceIdentifier, exception.GetType().Name);
            }
        }

        return Accepted(new PasswordRecoveryAcknowledgement(
            "If an account exists for that email address, password reset instructions have been sent."));
    }

    [HttpPost("reset-password")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> ResetPassword(PasswordResetRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!HasAllowedOrigin())
            return CsrfFailure();

        ApplicationUser? user = null;
        if (!string.IsNullOrWhiteSpace(request.Email))
            user = await userManager.FindByEmailAsync(request.Email.Trim());
        else if (Guid.TryParse(request.UserId, out var userId))
            user = await userManager.FindByIdAsync(userId.ToString());

        if (user is null || user.IsSuspended)
            return PasswordOperationFailure();

        var result = await userManager.ResetPasswordAsync(user, request.Token, request.NewPassword);
        if (!result.Succeeded)
            return PasswordOperationFailure();

        // The password mutation has committed; finish session revocation even if the client disconnects.
        await tokenService.RevokeAllSessionsAsync(user.Id, CancellationToken.None);
        return NoContent();
    }

    [HttpPost("change-password")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!HasAllowedOrigin())
            return CsrfFailure();
        if (!Guid.TryParse(User.FindFirst("sub")?.Value, out var userId))
            return InvalidCredentials();

        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null)
            return InvalidCredentials();

        var result = await userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
            return PasswordOperationFailure();

        // The password mutation has committed; finish session revocation even if the client disconnects.
        await tokenService.RevokeAllSessionsAsync(user.Id, CancellationToken.None);
        return NoContent();
    }

    [HttpPost("send-verification-email")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(EmailVerificationAcknowledgement), StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> SendVerificationEmail(EmailRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!HasAllowedOrigin())
            return CsrfFailure();

        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is not null && !user.EmailConfirmed && !user.IsSuspended)
            await TrySendVerificationEmailAsync(user, cancellationToken);

        return Accepted(new EmailVerificationAcknowledgement(
            "If an account exists for that email address, verification instructions have been sent."));
    }

    [HttpPost("verify-email")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> VerifyEmail(VerificationRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!HasAllowedOrigin())
            return CsrfFailure();

        ApplicationUser? user = null;
        if (!string.IsNullOrWhiteSpace(request.Email))
            user = await userManager.FindByEmailAsync(request.Email.Trim());
        else if (Guid.TryParse(request.UserId, out var userId))
            user = await userManager.FindByIdAsync(userId.ToString());

        // Treat confirmation as a single-use operation even if the underlying Identity
        // token remains valid for its configured lifespan.
        if (user is null || user.IsSuspended || user.EmailConfirmed)
            return EmailVerificationFailure();

        var result = await userManager.ConfirmEmailAsync(user, request.Token);
        return result.Succeeded ? NoContent() : EmailVerificationFailure();
    }

    private bool HasAllowedOrigin()
    {
        var origin = Request.Headers.Origin.ToString();
        return string.IsNullOrWhiteSpace(origin)
            || corsSettings.Value.AllowedOrigins.Contains(origin, StringComparer.Ordinal);
    }

    private bool HasValidCsrf()
    {
        var cookie = Request.Cookies[AuthenticationTokenService.CsrfCookieName];
        var header = Request.Headers[AuthenticationTokenService.CsrfHeaderName].ToString();
        if (string.IsNullOrWhiteSpace(cookie) || string.IsNullOrWhiteSpace(header))
            return false;
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(cookie),
            Encoding.UTF8.GetBytes(header));
    }

    private void WriteRefreshCookie(AuthenticationTokenService.TokenBundle issued)
        => Response.Cookies.Append(
            AuthenticationTokenService.RefreshCookieName,
            issued.RefreshToken,
            AuthenticationTokenService.RefreshCookieOptions(issued.ExpiresAtUtc));

    private void DeleteCookie(string name, bool httpOnly)
        => Response.Cookies.Delete(name, new CookieOptions
        {
            HttpOnly = httpOnly,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = "/"
        });

    private IActionResult CsrfFailure()
        => Problem(
            statusCode: StatusCodes.Status403Forbidden,
            title: "CSRF validation failed.",
            detail: "The request did not include a valid same-origin CSRF token.");

    private static bool IsDuplicateAccount(DbUpdateException exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is SqlException sql && sql.Number is 2601 or 2627)
                return true;
        }

        return false;
    }

    private IActionResult AccountConflict()
        => Problem(
            statusCode: StatusCodes.Status409Conflict,
            title: "Account already exists.",
            detail: "The supplied username or email address is already in use.");

    private IActionResult InvalidCredentials()
        => Problem(
            statusCode: StatusCodes.Status401Unauthorized,
            title: "Invalid credentials.",
            detail: "The supplied email or password is invalid.");

    private IActionResult PasswordOperationFailure()
        => Problem(
            statusCode: StatusCodes.Status400BadRequest,
            title: "Password operation could not be completed.",
            detail: "The supplied password or reset token is invalid or expired.");

    private string BuildResetUrl(string email, string token)
    {
        var baseUrl = configuration["Email:FrontendResetUrl"]?.TrimEnd('/')
            ?? "https://localhost:5173/reset-password";
        return $"{baseUrl}?email={Uri.EscapeDataString(email)}&token={Uri.EscapeDataString(token)}";
    }

    private async Task TrySendVerificationEmailAsync(ApplicationUser user, CancellationToken cancellationToken)
    {
        try
        {
            var token = await userManager.GenerateEmailConfirmationTokenAsync(user);
            var verificationUrl = BuildVerificationUrl(user.Email!, token);
            await emailSender.SendAsync(
                new EmailMessage(
                    user.Email!,
                    "Verify your SocialWorld email",
                    $"Use this link to verify your SocialWorld email:\n\n{verificationUrl}\n\nThis link expires in one hour."),
                cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(
                "Email verification message delivery failed for user {UserId}; correlation {CorrelationId}; errorType {ErrorType}",
                user.Id, HttpContext.TraceIdentifier, exception.GetType().Name);
        }
    }

    private IActionResult EmailVerificationFailure()
        => Problem(
            statusCode: StatusCodes.Status400BadRequest,
            title: "Email verification could not be completed.",
            detail: "The supplied email verification request is invalid or expired.");

    private string BuildVerificationUrl(string email, string token)
    {
        var baseUrl = configuration["Email:FrontendVerificationUrl"]?.TrimEnd('/')
            ?? "https://localhost:5173/verify-email";
        return $"{baseUrl}?email={Uri.EscapeDataString(email)}&token={Uri.EscapeDataString(token)}";
    }
}
