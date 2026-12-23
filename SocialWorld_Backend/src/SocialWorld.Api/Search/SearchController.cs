using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SocialWorld.Api.Follows;
using SocialWorld.Api.Posts;
using SocialWorld.Application.Posts;

namespace SocialWorld.Api.Search;

[ApiController]
[Route("api")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public sealed class SearchController(SearchService search, SearchPaging paging) : ControllerBase
{
    [HttpGet("search")]
    [ProducesResponseType(typeof(SearchPage), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Get([FromQuery] string? q, [FromQuery] string? type,
        [FromQuery] string? cursor, [FromQuery] int? limit, CancellationToken ct)
    {
        if (!Caller(out var viewer)) return Unavailable();
        if (!SearchRules.TryRead(q, type, out var input, out var errors)) return Invalid(errors);
        var text = Request.Query.ContainsKey("cursor") ? cursor ?? "" : null;
        if (!paging.TryRead(text, limit, "search:" + input.Type, input.Canonical, viewer, out var position, out var take, out errors))
            return Invalid(errors);
        var page = await search.SearchAsync(viewer, input, position, take, ct);
        return page is null ? Unavailable() : Ok(page);
    }

    [HttpGet("hashtags/{name}/posts")]
    [ProducesResponseType(typeof(FollowPage<PostView>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Hashtag(string name, [FromQuery] string? cursor, [FromQuery] int? limit, CancellationToken ct)
    {
        if (!Caller(out var viewer)) return Unavailable();
        if (!HashtagRules.TryNormalize(name, out var tag))
            return Invalid(new Dictionary<string, string[]> { ["name"] = ["Use a hashtag of 1 to 100 letters, numbers, combining marks or underscores."] });
        var text = Request.Query.ContainsKey("cursor") ? cursor ?? "" : null;
        if (!paging.TryRead(text, limit, "hashtag-posts", tag.NormalizedName, viewer, out var position, out var take, out var errors))
            return Invalid(errors);
        var page = await search.HashtagAsync(viewer, tag.NormalizedName, position, take, ct);
        return page is null ? Unavailable() : Ok(page);
    }

    private bool Caller(out Guid viewer) => Guid.TryParse(User.FindFirst("sub")?.Value, out viewer) && viewer != Guid.Empty;
    private ObjectResult Unavailable() => Problem(statusCode: 401, title: "Authentication required.");
    private ActionResult Invalid(IReadOnlyDictionary<string, string[]> errors)
    {
        foreach (var error in errors)
            foreach (var message in error.Value) ModelState.AddModelError(error.Key, message);
        return ValidationProblem(ModelState);
    }
}
