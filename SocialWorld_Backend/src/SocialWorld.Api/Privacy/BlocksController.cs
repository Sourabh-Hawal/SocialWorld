using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SocialWorld.Api.Follows;

namespace SocialWorld.Api.Privacy;

[ApiController]
[Route("api/blocks")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public sealed class BlocksController(BlockService blocks) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(FollowPage<BlockedAccountItem>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> List(
        [FromQuery] string? cursor, [FromQuery] int? limit, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!TryGetUserId(out var callerId))
            return Unavailable();
        if (!FollowPaging.TryRead(cursor, limit, out var position, out var take, out var errors))
        {
            var problem = new ValidationProblemDetails(
                errors.ToDictionary(item => item.Key, item => item.Value, StringComparer.Ordinal))
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Validation failed",
                Type = "about:blank",
                Detail = "One or more supplied values are invalid."
            };
            problem.Extensions["traceId"] = HttpContext.TraceIdentifier;
            return BadRequest(problem);
        }

        return Ok(await blocks.ListAsync(callerId, position, take, cancellationToken));
    }

    [HttpPut("{userId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Block(Guid userId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!TryGetUserId(out var callerId))
            return Unavailable();
        return Respond(await blocks.BlockAsync(callerId, userId, cancellationToken));
    }

    [HttpDelete("{userId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Unblock(Guid userId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!TryGetUserId(out var callerId))
            return Unavailable();
        return Respond(await blocks.UnblockAsync(callerId, userId, cancellationToken));
    }

    private IActionResult Respond(FollowCommandResult result) => result switch
    {
        FollowCommandResult.Removed => NoContent(),
        FollowCommandResult.Self => Problem(
            statusCode: StatusCodes.Status400BadRequest,
            title: "You cannot block yourself.",
            detail: "Choose another account."),
        FollowCommandResult.NotFound => Problem(
            statusCode: StatusCodes.Status404NotFound,
            title: "Account was not found.",
            detail: "The requested account was not found."),
        _ => Unavailable()
    };

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirst("sub")?.Value, out userId);

    private IActionResult Unavailable() => Problem(
        statusCode: StatusCodes.Status401Unauthorized,
        title: "Account is not available.",
        detail: "A valid bearer token is required.");
}
