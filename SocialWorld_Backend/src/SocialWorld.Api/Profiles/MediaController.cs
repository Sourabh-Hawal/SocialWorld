using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SocialWorld.Api.Posts;
using SocialWorld.Api.Stories;
using SocialWorld.Api.Reels;

namespace SocialWorld.Api.Profiles;

[ApiController]
[Route("api/media")]
public sealed class MediaController(UserProfileService profiles, PostService posts, StoryService stories, ReelService reels) : ControllerBase
{
    [HttpGet("{assetId:guid}")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [Produces("image/jpeg", "image/png", "video/mp4", "video/webm")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid assetId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!Guid.TryParse(User.FindFirst("sub")?.Value, out var viewerId))
        {
            return Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Account is not available.",
                detail: "A valid bearer token is required.");
        }

        var opened = await profiles.OpenAvatarAsync(assetId, viewerId, cancellationToken)
            ?? await posts.OpenMediaAsync(assetId, viewerId, cancellationToken)
            ?? await stories.OpenMediaAsync(assetId, viewerId, cancellationToken)
            ?? await reels.OpenMediaAsync(assetId, viewerId, cancellationToken);
        if (opened is null)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Media was not found.",
                detail: "The requested media was not found.");
        }

        Response.Headers.ContentDisposition = "inline";
        Response.Headers["Accept-Ranges"] = "bytes";
        return File(opened.Content, opened.ContentType, enableRangeProcessing: true);
    }
}
