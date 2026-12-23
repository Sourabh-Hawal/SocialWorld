using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SocialWorld.Api.Follows;
using SocialWorld.Api.Posts;

namespace SocialWorld.Api.Engagement;

[ApiController]
[Route("api")]
[Authorize]
public sealed class EngagementController(EngagementService service, EngagementPaging paging) : ControllerBase
{
    [HttpGet("posts/{postId:guid}/engagement")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PostEngagement), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    public async Task<IActionResult> Get(Guid postId, CancellationToken ct) =>
        await service.ReadAsync(postId, Caller(), ct) is { } value ? Ok(value) : Missing();

    [HttpPut("posts/{postId:guid}/likes/me")]
    [HttpDelete("posts/{postId:guid}/likes/me")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ProblemDetails), 401)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    [ProducesResponseType(typeof(ProblemDetails), 409)]
    public async Task<IActionResult> Like(Guid postId, CancellationToken ct) => Caller() is Guid caller
        ? Status(await service.SetPostAsync(caller, postId, false, HttpMethods.IsPut(Request.Method), ct)) : Unavailable();

    [HttpPut("posts/{postId:guid}/saved/me")]
    [HttpDelete("posts/{postId:guid}/saved/me")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ProblemDetails), 401)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    [ProducesResponseType(typeof(ProblemDetails), 409)]
    public async Task<IActionResult> Save(Guid postId, CancellationToken ct) => Caller() is Guid caller
        ? Status(await service.SetPostAsync(caller, postId, true, HttpMethods.IsPut(Request.Method), ct)) : Unavailable();

    [HttpGet("posts/{postId:guid}/likes")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(FollowPage<LikerView>), 200)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    public async Task<IActionResult> Likes(Guid postId, [FromQuery] string? cursor, [FromQuery] int? limit, CancellationToken ct)
    {
        if (!ReadPage(cursor, limit, "likes", postId, out var position, out var take)) return ValidationProblem(ModelState);
        return await service.LikesAsync(postId, Caller(), position, take, ct) is { } page ? Ok(page) : Missing();
    }

    [HttpGet("posts/{postId:guid}/comments")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(FollowPage<CommentView>), 200)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    public async Task<IActionResult> Comments(Guid postId, [FromQuery] string? cursor, [FromQuery] int? limit, CancellationToken ct)
    {
        if (!ReadPage(cursor, limit, "comments", postId, out var position, out var take)) return ValidationProblem(ModelState);
        return await service.CommentsAsync(postId, Caller(), position, take, ct) is { } page ? Ok(page) : Missing();
    }

    [HttpPost("posts/{postId:guid}/comments")]
    [ProducesResponseType(typeof(CommentView), 201)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 401)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    [ProducesResponseType(typeof(ProblemDetails), 409)]
    public async Task<IActionResult> Create(Guid postId, CreateCommentRequest request, CancellationToken ct)
    {
        if (Caller() is not Guid caller) return Unavailable();
        if (!CommentRules.TryBody(request.Body, out var body)) return InvalidBody();
        var result = await service.CreateAsync(caller, postId, body, request.ParentCommentId, ct);
        if (result.Comment is { } comment)
        {
            Response.Headers.ETag = $"\"{comment.Version}\"";
            return Created($"/api/posts/{postId:D}/comments", comment);
        }
        if (result.Status == InteractionStatus.InvalidParent)
        {
            ModelState.AddModelError("parentCommentId", "Reply to an available top-level comment on this post.");
            return ValidationProblem(ModelState);
        }
        return Status(result.Status);
    }

    [HttpPatch("comments/{commentId:guid}")]
    [ProducesResponseType(typeof(CommentView), 200)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 401)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    [ProducesResponseType(typeof(ProblemDetails), 409)]
    [ProducesResponseType(typeof(ProblemDetails), 412)]
    [ProducesResponseType(typeof(ProblemDetails), 428)]
    public async Task<IActionResult> Edit(Guid commentId, EditCommentRequest request, CancellationToken ct)
    {
        if (Caller() is not Guid caller) return Unavailable();
        if (!CommentRules.TryBody(request.Body, out var body)) return InvalidBody();
        if (!Request.Headers.ContainsKey("If-Match")) return Problem(statusCode: 428, title: "A comment version is required.");
        var text = Request.Headers.IfMatch.ToString().Trim();
        byte[] version;
        try { version = Convert.FromBase64String(text.Trim('"')); }
        catch (FormatException) { version = []; }
        var result = await service.EditAsync(caller, commentId, body, version, ct);
        if (result.Comment is not { } comment) return Status(result.Status);
        Response.Headers.ETag = $"\"{comment.Version}\"";
        return Ok(comment);
    }

    [HttpDelete("comments/{commentId:guid}")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ProblemDetails), 401)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    [ProducesResponseType(typeof(ProblemDetails), 409)]
    public async Task<IActionResult> Delete(Guid commentId, CancellationToken ct) => Caller() is Guid caller
        ? Status(await service.DeleteAsync(caller, commentId, ct)) : Unavailable();

    [HttpPut("comments/{commentId:guid}/likes/me")]
    [HttpDelete("comments/{commentId:guid}/likes/me")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ProblemDetails), 401)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    [ProducesResponseType(typeof(ProblemDetails), 409)]
    public async Task<IActionResult> CommentLike(Guid commentId, CancellationToken ct) => Caller() is Guid caller
        ? Status(await service.SetCommentLikeAsync(caller, commentId, HttpMethods.IsPut(Request.Method), ct)) : Unavailable();

    [HttpGet("saved")]
    [ProducesResponseType(typeof(FollowPage<PostView>), 200)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 401)]
    public async Task<IActionResult> Saved([FromQuery] string? cursor, [FromQuery] int? limit, CancellationToken ct)
    {
        if (Caller() is not Guid caller) return Unavailable();
        if (!ReadPage(cursor, limit, "saved", caller, out var position, out var take)) return ValidationProblem(ModelState);
        return await service.SavedAsync(caller, position, take, ct) is { } page ? Ok(page) : Unavailable();
    }

    private Guid? Caller() => Guid.TryParse(User.FindFirst("sub")?.Value, out var id) && id != Guid.Empty ? id : null;
    private bool ReadPage(string? cursor, int? limit, string kind, Guid resource, out FollowCursor? position, out int take)
    {
        var text = Request.Query.ContainsKey("cursor") ? cursor ?? "" : null;
        if (paging.TryRead(text, limit, kind, resource, Caller(), out position, out take, out var errors)) return true;
        foreach (var error in errors)
            foreach (var message in error.Value) ModelState.AddModelError(error.Key, message);
        return false;
    }
    private IActionResult InvalidBody()
    {
        ModelState.AddModelError("body", "Use 1 to 2000 non-whitespace characters.");
        return ValidationProblem(ModelState);
    }
    private IActionResult Status(InteractionStatus status) => status switch
    {
        InteractionStatus.Ok => NoContent(),
        InteractionStatus.Unavailable => Unavailable(),
        InteractionStatus.Stale => Problem(statusCode: 412, title: "The comment changed. Reload before editing."),
        InteractionStatus.Conflict => Problem(statusCode: 409, title: "The interaction could not be completed. Try again."),
        _ => Missing()
    };
    private ObjectResult Missing() => Problem(statusCode: 404, title: "This content is unavailable.");
    private ObjectResult Unavailable() => Problem(statusCode: 401, title: "Authentication required.");
}
