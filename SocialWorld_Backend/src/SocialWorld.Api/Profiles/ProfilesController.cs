using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using SocialWorld.Infrastructure.Media;

namespace SocialWorld.Api.Profiles;

[ApiController]
[Route("api/profiles")]
public sealed class ProfilesController(UserProfileService profiles, IOptions<MediaStorageOptions> mediaOptions) : ControllerBase
{
    [HttpGet("{username}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ProfileView), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByUsername(string username, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var caller = Guid.TryParse(User.FindFirst("sub")?.Value, out var callerId) ? callerId : (Guid?)null;
        var profile = await profiles.ReadByUsernameAsync(username, caller, cancellationToken);
        if (profile is null)
            return MissingProfile();
        WriteVersion(profile.Version);
        return Ok(profile);
    }

    [HttpPatch("me")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [ProducesResponseType(typeof(ProfileView), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status412PreconditionFailed)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status428PreconditionRequired)]
    public async Task<IActionResult> Update(UpdateProfileRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!TryGetUserId(out var userId))
            return Unavailable();
        if (!TryReadVersion(Request, out var version))
            return PreconditionRequired();
        if (version.Length == 0)
            return Stale();

        var result = await profiles.UpdateAsync(userId, request, version, cancellationToken);
        return result switch
        {
            ProfileCommandResult.Ok ok => Written(ok.Profile),
            ProfileCommandResult.Invalid invalid => Validation(invalid.Errors),
            ProfileCommandResult.Stale => Stale(),
            _ => Unavailable()
        };
    }

    [HttpPost("me/avatar")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [EnableRateLimiting("media")]
    [RequestSizeLimit(11 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 11 * 1024 * 1024)]
    [ProducesResponseType(typeof(ProfileView), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status415UnsupportedMediaType)]
    public async Task<IActionResult> Upload(IFormFile? file, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!TryGetUserId(out var userId))
            return Unavailable();
        if (file is null || file.Length == 0)
            return ImageProblem(StatusCodes.Status400BadRequest, "The image could not be read.", "Choose a JPEG or PNG profile picture.");

        var limit = mediaOptions.Value.MaxAvatarBytes;
        if (file.Length > limit)
            return TooLarge();

        await using var source = file.OpenReadStream();
        using var buffer = new MemoryStream();
        var rented = new byte[81920];
        long total = 0;
        int read;
        while ((read = await source.ReadAsync(rented, cancellationToken)) > 0)
        {
            total += read;
            if (total > limit)
                return TooLarge();
            buffer.Write(rented, 0, read);
        }

        var result = await profiles.UploadAvatarAsync(userId, buffer.ToArray(), cancellationToken);
        return result switch
        {
            ProfileCommandResult.Ok ok => Written(ok.Profile),
            ProfileCommandResult.TooLarge => TooLarge(),
            ProfileCommandResult.UnsupportedMedia => ImageProblem(
                StatusCodes.Status415UnsupportedMediaType,
                "The image type is not supported.",
                "Profile pictures must be JPEG or PNG images."),
            ProfileCommandResult.RejectedDimensions => ImageProblem(
                StatusCodes.Status400BadRequest,
                "The image dimensions are not supported.",
                "Use an image no larger than 4096 pixels on an edge."),
            ProfileCommandResult.CorruptImage => ImageProblem(
                StatusCodes.Status400BadRequest,
                "The image could not be read.",
                "Choose a JPEG or PNG profile picture."),
            ProfileCommandResult.Conflict => Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "The profile picture changed.",
                detail: "Reload the profile and upload the picture again."),
            _ => Unavailable()
        };
    }

    [HttpDelete("me/avatar")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Remove(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!TryGetUserId(out var userId))
            return Unavailable();
        var result = await profiles.RemoveAvatarAsync(userId, cancellationToken);
        return result switch
        {
            ProfileCommandResult.Removed => NoContent(),
            ProfileCommandResult.Conflict => Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "The profile picture changed.",
                detail: "Reload the profile and try again."),
            _ => Unavailable()
        };
    }

    private IActionResult Written(ProfileView profile)
    {
        WriteVersion(profile.Version);
        return Ok(profile);
    }

    private void WriteVersion(string? version)
    {
        if (!string.IsNullOrWhiteSpace(version))
            Response.Headers.ETag = $"\"{version}\"";
    }

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirst("sub")?.Value, out userId);

    private static bool TryReadVersion(HttpRequest request, out byte[] version)
    {
        version = [];
        if (!request.Headers.TryGetValue("If-Match", out var values) || values.Count == 0)
            return false;
        var text = values.ToString().Trim();
        if (text.Length == 0 || text == "*")
            return false;
        if (text.StartsWith("W/", StringComparison.OrdinalIgnoreCase))
            text = text[2..].Trim();
        if (text.Length >= 2 && text[0] == '"' && text[^1] == '"')
            text = text[1..^1];
        try
        {
            version = Convert.FromBase64String(text);
            return true;
        }
        catch (FormatException)
        {
            version = [];
            return true;
        }
    }

    private IActionResult Validation(IReadOnlyDictionary<string, string[]> errors)
    {
        var problem = new ValidationProblemDetails(errors.ToDictionary(item => item.Key, item => item.Value, StringComparer.Ordinal))
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Validation failed",
            Type = "about:blank",
            Detail = "One or more supplied values are invalid."
        };
        problem.Extensions["traceId"] = HttpContext.TraceIdentifier;
        return BadRequest(problem);
    }

    private IActionResult MissingProfile() => Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "Profile was not found.",
        detail: "The requested profile was not found.");

    private IActionResult Unavailable() => Problem(
        statusCode: StatusCodes.Status401Unauthorized,
        title: "Account is not available.",
        detail: "A valid bearer token is required.");

    private IActionResult PreconditionRequired() => Problem(
        statusCode: StatusCodes.Status428PreconditionRequired,
        title: "If-Match is required.",
        detail: "Reload the profile before saving it.");

    private IActionResult Stale() => Problem(
        statusCode: StatusCodes.Status412PreconditionFailed,
        title: "The profile changed.",
        detail: "Reload the profile and try again.");

    private IActionResult TooLarge() => Problem(
        statusCode: StatusCodes.Status413PayloadTooLarge,
        title: "The image is too large.",
        detail: "The profile picture is larger than the allowed size.");

    private IActionResult ImageProblem(int status, string title, string detail) =>
        Problem(statusCode: status, title: title, detail: detail);
}
