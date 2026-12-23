using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SocialWorld.Api.Follows;

[ApiController]
[Route("api")]
public sealed class FollowsController(FollowService follows) : ControllerBase
{
    [HttpPut("follows/{userId:guid}")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [ProducesResponseType(typeof(FollowStatusView), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Follow(Guid userId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!TryGetUserId(out var callerId))
            return Unavailable();
        var result = await follows.FollowAsync(callerId, userId, cancellationToken);
        return result switch
        {
            FollowCommandResult.Status status => Ok(new FollowStatusView(userId, status.State)),
            FollowCommandResult.Self => SelfFollow(),
            FollowCommandResult.NotFound => MissingAccount(),
            FollowCommandResult.Blocked => Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "You blocked this account.",
                detail: "Unblock the account before following it."),
            _ => Unavailable()
        };
    }

    [HttpDelete("follows/{userId:guid}")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Unfollow(Guid userId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!TryGetUserId(out var callerId))
            return Unavailable();
        var result = await follows.UnfollowAsync(callerId, userId, cancellationToken);
        return result switch
        {
            FollowCommandResult.Removed => NoContent(),
            FollowCommandResult.Self => SelfFollow(),
            _ => MissingAccount()
        };
    }

    [HttpGet("users/{userId:guid}/followers")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(FollowPage<FollowListItem>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Followers(
        Guid userId, [FromQuery] string? cursor, [FromQuery] int? limit, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!FollowPaging.TryRead(cursor, limit, out var position, out var take, out var errors))
            return Validation(errors);
        var page = await follows.FollowersAsync(userId, CallerOrNull(), position, take, cancellationToken);
        return page is null ? MissingAccount() : Ok(page);
    }

    [HttpGet("users/{userId:guid}/following")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(FollowPage<FollowListItem>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Following(
        Guid userId, [FromQuery] string? cursor, [FromQuery] int? limit, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!FollowPaging.TryRead(cursor, limit, out var position, out var take, out var errors))
            return Validation(errors);
        var page = await follows.FollowingAsync(userId, CallerOrNull(), position, take, cancellationToken);
        return page is null ? MissingAccount() : Ok(page);
    }

    [HttpGet("follow-requests")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [ProducesResponseType(typeof(FollowPage<FollowRequestItem>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Requests(
        [FromQuery] string? cursor, [FromQuery] int? limit, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!TryGetUserId(out var callerId))
            return Unavailable();
        if (!FollowPaging.TryRead(cursor, limit, out var position, out var take, out var errors))
            return Validation(errors);
        return Ok(await follows.IncomingRequestsAsync(callerId, position, take, cancellationToken));
    }

    [HttpPost("follow-requests/{requestId:guid}/approve")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Approve(Guid requestId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!TryGetUserId(out var callerId))
            return Unavailable();
        var result = await follows.ApproveAsync(callerId, requestId, cancellationToken);
        return result is FollowCommandResult.Removed ? NoContent() : MissingRequest();
    }

    [HttpDelete("follow-requests/{requestId:guid}")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Decline(Guid requestId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!TryGetUserId(out var callerId))
            return Unavailable();
        var result = await follows.DeclineAsync(callerId, requestId, cancellationToken);
        return result is FollowCommandResult.Removed ? NoContent() : MissingRequest();
    }

    private Guid? CallerOrNull() => TryGetUserId(out var callerId) ? callerId : null;

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirst("sub")?.Value, out userId);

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

    private IActionResult SelfFollow() => Problem(
        statusCode: StatusCodes.Status400BadRequest,
        title: "You cannot follow yourself.",
        detail: "Choose another account.");

    private IActionResult MissingAccount() => Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "Account was not found.",
        detail: "The requested account was not found.");

    private IActionResult MissingRequest() => Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "Follow request was not found.",
        detail: "The follow request was not found or was already handled.");

    private IActionResult Unavailable() => Problem(
        statusCode: StatusCodes.Status401Unauthorized,
        title: "Account is not available.",
        detail: "A valid bearer token is required.");
}
