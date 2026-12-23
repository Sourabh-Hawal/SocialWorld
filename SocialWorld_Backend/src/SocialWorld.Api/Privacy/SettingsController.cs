using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SocialWorld.Api.Follows;

namespace SocialWorld.Api.Privacy;

[ApiController]
[Route("api/settings/me")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public sealed class SettingsController(SettingsService settings, FollowService follows) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(SettingsView), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!TryGetUserId(out var userId))
            return Unavailable();
        var view = await settings.ReadAsync(userId, cancellationToken);
        return view is null ? Unavailable() : Written(view);
    }

    [HttpPatch]
    [ProducesResponseType(typeof(SettingsView), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status412PreconditionFailed)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status428PreconditionRequired)]
    public async Task<IActionResult> Update(UpdateSettingsRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!TryGetUserId(out var userId))
            return Unavailable();
        if (!TryReadVersion(Request, out var version))
            return Problem(
                statusCode: StatusCodes.Status428PreconditionRequired,
                title: "If-Match is required.",
                detail: "Reload your settings before saving them.");
        if (version.Length == 0)
            return Stale();

        var result = await settings.UpdateAsync(userId, request, version, cancellationToken);
        return result switch
        {
            SettingsCommandResult.Ok ok => Written(ok.Settings),
            SettingsCommandResult.Invalid invalid => Validation(invalid.Errors),
            SettingsCommandResult.Stale => Stale(),
            _ => Unavailable()
        };
    }

    [HttpPut("private")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public Task<IActionResult> MakePrivate(CancellationToken cancellationToken) =>
        SetPrivateAsync(true, cancellationToken);

    [HttpDelete("private")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public Task<IActionResult> MakePublic(CancellationToken cancellationToken) =>
        SetPrivateAsync(false, cancellationToken);

    private async Task<IActionResult> SetPrivateAsync(bool isPrivate, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (TryGetUserId(out var userId) && await follows.SetPrivateAsync(userId, isPrivate, cancellationToken))
            return NoContent();
        return Unavailable();
    }

    private IActionResult Written(SettingsView view)
    {
        Response.Headers.ETag = $"\"{view.Version}\"";
        return Ok(view);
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
        }
        catch (FormatException)
        {
            version = [];
        }

        return true;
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

    private IActionResult Stale() => Problem(
        statusCode: StatusCodes.Status412PreconditionFailed,
        title: "Your settings changed.",
        detail: "Reload your settings and try again.");

    private IActionResult Unavailable() => Problem(
        statusCode: StatusCodes.Status401Unauthorized,
        title: "Account is not available.",
        detail: "A valid bearer token is required.");
}
