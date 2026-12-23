using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using SocialWorld.Api.Follows;
using SocialWorld.Infrastructure.Media;

namespace SocialWorld.Api.Reels;

[ApiController]
[Route("api/reels")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public sealed class ReelsController(ReelService reels, IOptions<MediaStorageOptions> mediaOptions) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? cursor, [FromQuery] int? limit, CancellationToken ct)
    {
        if (!TryUser(out var userId)) return Unavailable();
        if (!FollowPaging.TryRead(cursor, limit, out var position, out var take, out var errors)) return Validation(errors);
        var page = await reels.ListAsync(userId, position, take, ct);
        return page is null ? Unavailable() : Ok(page);
    }

    [HttpPost]
    [EnableRateLimiting("media")]
    [RequestSizeLimit(101L * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 101L * 1024 * 1024)]
    public async Task<IActionResult> Create(IFormFile? file, CancellationToken ct)
    {
        if (!TryUser(out var userId)) return Unavailable();
        file ??= Request.HasFormContentType ? (await Request.ReadFormAsync(ct)).Files.GetFile("video") ?? Request.Form.Files.GetFile("reel") : null;
        if (file is null || file.Length == 0) return MediaProblem(400, "The reel video could not be read.", "Attach one MP4 or WebM video.");
        if (file.Length > mediaOptions.Value.MaxReelBytes) return TooLarge();
        using var buffer = new MemoryStream(checked((int)Math.Min(file.Length, int.MaxValue)));
        await using var input = file.OpenReadStream();
        await input.CopyToAsync(buffer, ct);
        var form = Request.HasFormContentType ? await Request.ReadFormAsync(ct) : null;
        // An absent optional field must stay null; StringValues.ToString() would turn it into "" and fail the blank-field rule.
        var result = await reels.CreateAsync(userId, buffer.ToArray(), file.ContentType,
            FormText(form, "caption"), FormText(form, "location"), ct);
        return result switch
        {
            ReelCommandResult.Created created => CreatedAtAction(nameof(Get), new { id = created.Reel.Id }, created.Reel),
            ReelCommandResult.Invalid invalid => Validation(invalid.Errors),
            ReelCommandResult.TooLarge => TooLarge(),
            ReelCommandResult.UnsupportedMedia => MediaProblem(415, "The reel video type is not supported.", "Reels accept approved MP4 or WebM video.") ,
            ReelCommandResult.InvalidDuration => MediaProblem(400, "The reel duration is invalid.", "Reels must include a duration between 1 and 60 seconds."),
            ReelCommandResult.CorruptMedia => MediaProblem(400, "The reel video could not be read.", "Choose a valid MP4 or WebM file."),
            _ => Unavailable()
        };
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct) => await reels.ReadAsync(id, UserId(), ct) is { } reel ? Ok(reel) : Missing();

    [HttpPost("{id:guid}/views")]
    public async Task<IActionResult> View(Guid id, CancellationToken ct) => (await reels.RecordViewAsync(id, UserId(), ct)) switch
    {
        ReelCommandResult.Recorded => NoContent(),
        ReelCommandResult.NotFound => Missing(),
        _ => Unavailable()
    };

    private static string? FormText(IFormCollection? form, string key) =>
        form is not null && form.TryGetValue(key, out var value) ? value.ToString() : null;

    private Guid UserId() => Guid.TryParse(User.FindFirst("sub")?.Value, out var id) ? id : Guid.Empty;
    private bool TryUser(out Guid id) => Guid.TryParse(User.FindFirst("sub")?.Value, out id);
    private IActionResult Validation(IReadOnlyDictionary<string, string[]> errors) => BadRequest(new ValidationProblemDetails(errors.ToDictionary(item => item.Key, item => item.Value)));
    private IActionResult Unavailable() => Problem(statusCode: 401, title: "Account is not available.", detail: "A valid bearer token is required.");
    private IActionResult Missing() => Problem(statusCode: 404, title: "Reel was not found.", detail: "The reel is unavailable or not visible to this account.");
    private IActionResult TooLarge() => Problem(statusCode: 413, title: "The reel video is too large.", detail: $"Reels are limited to {mediaOptions.Value.MaxReelBytes / 1024 / 1024} MiB.");
    private IActionResult MediaProblem(int status, string title, string detail) => Problem(statusCode: status, title: title, detail: detail);
}
