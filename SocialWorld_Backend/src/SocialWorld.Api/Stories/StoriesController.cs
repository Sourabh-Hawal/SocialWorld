using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using SocialWorld.Api.Follows;
using SocialWorld.Infrastructure.Media;

namespace SocialWorld.Api.Stories;

[ApiController]
[Route("api/stories")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public sealed class StoriesController(StoryService stories, StoryPaging paging, IOptions<MediaStorageOptions> mediaOptions) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(FollowPage<StoryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> List([FromQuery] string? cursor, [FromQuery] int? limit, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (!TryUser(out var userId)) return Unavailable();
        if (!paging.TryRead(cursor, limit, "stories", userId, out var position, out var take, out var errors))
            return Validation(errors);
        var page = await stories.ListAsync(userId, position, take, ct);
        return page is null ? Unavailable() : Ok(page);
    }

    [HttpPost]
    [EnableRateLimiting("media")]
    [RequestSizeLimit(101L * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 101L * 1024 * 1024)]
    [ProducesResponseType(typeof(StoryDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status415UnsupportedMediaType)]
    public async Task<IActionResult> Upload(IFormFile? file, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (!TryUser(out var userId)) return Unavailable();
        file ??= Request.HasFormContentType
            ? (await Request.ReadFormAsync(ct)).Files.GetFile("media")
                ?? Request.Form.Files.GetFile("story")
            : null;
        if (file is null || file.Length == 0)
            return MediaProblem(StatusCodes.Status400BadRequest, "The story media could not be read.", "Attach one image or video file.");
        if (file.Length > mediaOptions.Value.MaxStoryBytes)
            return TooLarge();

        await using var input = file.OpenReadStream();
        using var buffer = new MemoryStream(capacity: checked((int)Math.Min(file.Length, int.MaxValue)));
        var rented = new byte[81920];
        long total = 0;
        int read;
        while ((read = await input.ReadAsync(rented, ct)) > 0)
        {
            total += read;
            if (total > mediaOptions.Value.MaxStoryBytes) return TooLarge();
            buffer.Write(rented, 0, read);
        }
        var result = await stories.UploadAsync(userId, buffer.ToArray(), file.ContentType, ct);
        return result switch
        {
            StoryCommandResult.Created created => CreatedAtAction(nameof(Get), new { id = created.Story.Id }, created.Story),
            StoryCommandResult.TooLarge => TooLarge(),
            StoryCommandResult.UnsupportedMedia => MediaProblem(StatusCodes.Status415UnsupportedMediaType,
                "The story media type is not supported.", "Stories accept JPEG, PNG, MP4 or WebM media."),
            StoryCommandResult.RejectedDimensions => MediaProblem(StatusCodes.Status400BadRequest,
                "The story image dimensions are not supported.", "Use an image no larger than 4096 pixels on an edge."),
            StoryCommandResult.CorruptMedia => MediaProblem(StatusCodes.Status400BadRequest,
                "The story media could not be read.", "Choose a valid JPEG, PNG, MP4 or WebM file."),
            _ => Unavailable()
        };
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(StoryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (!TryUser(out var userId)) return Unavailable();
        var story = await stories.ReadAsync(id, userId, ct);
        return story is null ? MissingStory() : Ok(story);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (!TryUser(out var userId)) return Unavailable();
        return (await stories.DeleteAsync(id, userId, ct)) switch
        {
            StoryCommandResult.Removed => NoContent(),
            StoryCommandResult.NotFound => MissingStory(),
            _ => Unavailable()
        };
    }

    [HttpPut("{id:guid}/views/me")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> View(Guid id, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (!TryUser(out var userId)) return Unavailable();
        return (await stories.MarkViewedAsync(id, userId, ct)) switch
        {
            StoryCommandResult.Removed => NoContent(),
            StoryCommandResult.NotFound => MissingStory(),
            _ => Unavailable()
        };
    }

    [HttpGet("{id:guid}/viewers")]
    [ProducesResponseType(typeof(FollowPage<StoryViewerDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Viewers(Guid id, [FromQuery] string? cursor, [FromQuery] int? limit, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (!TryUser(out var userId)) return Unavailable();
        if (!paging.TryRead(cursor, limit, $"viewers:{id:D}", userId, out var position, out var take, out var errors))
            return Validation(errors);
        var page = await stories.ListViewersAsync(id, userId, position, take, ct);
        return page is null ? MissingStory() : Ok(page);
    }

    private bool TryUser(out Guid id) => Guid.TryParse(User.FindFirst("sub")?.Value, out id);

    private IActionResult Validation(IReadOnlyDictionary<string, string[]> errors)
    {
        var problem = new ValidationProblemDetails(errors.ToDictionary(item => item.Key, item => item.Value, StringComparer.Ordinal))
        {
            Status = StatusCodes.Status400BadRequest, Title = "Validation failed", Type = "about:blank",
            Detail = "One or more supplied values are invalid."
        };
        problem.Extensions["traceId"] = HttpContext.TraceIdentifier;
        return BadRequest(problem);
    }

    private IActionResult Unavailable() => Problem(statusCode: StatusCodes.Status401Unauthorized,
        title: "Account is not available.", detail: "A valid bearer token is required.");
    private IActionResult MissingStory() => Problem(statusCode: StatusCodes.Status404NotFound,
        title: "Story was not found.", detail: "The story is unavailable, expired or not visible to this account.");
    private IActionResult TooLarge() => Problem(statusCode: StatusCodes.Status413PayloadTooLarge,
        title: "The story media is too large.", detail: "The story media exceeds the configured size limit.");
    private IActionResult MediaProblem(int status, string title, string detail) => Problem(statusCode: status, title: title, detail: detail);
}
