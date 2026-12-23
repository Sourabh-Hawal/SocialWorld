using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SocialWorld.Api.Follows;
using SocialWorld.Api.Posts;

namespace SocialWorld.Api.Feed;

[ApiController]
[Route("api/feed")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public sealed class FeedController(FeedService feed, FeedPaging paging) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(FollowPage<PostView>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Get([FromQuery] string? cursor, [FromQuery] int? limit, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirst("sub")?.Value, out var callerId) || callerId == Guid.Empty)
            return Problem(statusCode: 401, title: "Authentication required.");
        var cursorText = Request.Query.ContainsKey("cursor") ? cursor ?? string.Empty : null;
        if (!paging.TryRead(cursorText, limit, callerId, out var position, out var take, out var errors))
        {
            foreach (var error in errors)
                foreach (var message in error.Value)
                    ModelState.AddModelError(error.Key, message);
            return ValidationProblem(ModelState);
        }
        var page = await feed.ReadAsync(callerId, position, take, cancellationToken);
        return page is null ? Problem(statusCode: 401, title: "Authentication required.") : Ok(page);
    }
}
