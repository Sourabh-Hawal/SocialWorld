using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SocialWorld.Api.Explore;

[ApiController]
[Route("api")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public sealed class ExploreController(ExploreService explore, ExplorePaging paging) : ControllerBase
{
    [HttpGet("explore")]
    [ProducesResponseType(typeof(ExplorePage), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Get([FromQuery] string? cursor, [FromQuery] int? limit, CancellationToken ct)
    {
        if (!Caller(out var viewer))
            return Unavailable();
        var text = Request.Query.ContainsKey("cursor") ? cursor ?? "" : null;
        if (!paging.TryRead(text, limit, viewer, out var position, out var take, out var errors))
            return Invalid(errors);
        var page = await explore.ReadAsync(viewer, position, take, ct);
        return page is null ? Unavailable() : Ok(page);
    }

    private bool Caller(out Guid viewer) =>
        Guid.TryParse(User.FindFirst("sub")?.Value, out viewer) && viewer != Guid.Empty;

    private ObjectResult Unavailable() =>
        Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Authentication required.");

    private ActionResult Invalid(IReadOnlyDictionary<string, string[]> errors)
    {
        foreach (var error in errors)
            foreach (var message in error.Value)
                ModelState.AddModelError(error.Key, message);
        return ValidationProblem(ModelState);
    }
}
