using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using SocialWorld.Api.Follows;
using SocialWorld.Infrastructure.Media;

namespace SocialWorld.Api.Posts;

[ApiController]
[Route("api")]
public sealed class PostsController(PostService posts, IOptions<MediaStorageOptions> mediaOptions) : ControllerBase
{
    private static readonly JsonSerializerOptions FormJson = new()
    {
        PropertyNameCaseInsensitive = true
    };

    [HttpPost("posts")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [EnableRateLimiting("media")]
    [RequestSizeLimit(101L * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 101L * 1024 * 1024)]
    [ProducesResponseType(typeof(PostView), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status415UnsupportedMediaType)]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!TryGetUserId(out var userId))
            return Unavailable();
        if (!Request.HasFormContentType)
        {
            return Problem(
                statusCode: StatusCodes.Status415UnsupportedMediaType,
                title: "Use multipart form data.",
                detail: "Create a post with image files and optional caption fields.");
        }

        var form = await Request.ReadFormAsync(cancellationToken);
        var images = new List<(ReadOnlyMemory<byte> Bytes, string? AltText)>();
        var limit = mediaOptions.Value.MaxPostImageBytes;
        var files = form.Files.GetFiles("images");
        if (files.Count == 0)
            files = form.Files.GetFiles("image");
        foreach (var file in files)
        {
            if (file.Length == 0)
                return ImageProblem(StatusCodes.Status400BadRequest, "The image could not be read.", "Choose JPEG or PNG images.");
            if (file.Length > limit)
                return TooLarge();
            await using var source = file.OpenReadStream();
            using var buffer = new MemoryStream();
            var rented = new byte[81920];
            long total = 0;
            int read;
            while ((read = await source.ReadAsync(rented, cancellationToken)) > 0)
            {
                total += read;
                if (total > limit)
                    return TooLarge();
                buffer.Write(rented, 0, read);
            }

            images.Add((buffer.ToArray(), null));
        }

        var altTexts = form["altText"].Concat(form["altTexts"]).Where(value => value is not null).Select(value => value!).ToList();
        for (var index = 0; index < images.Count && index < altTexts.Count; index++)
            images[index] = (images[index].Bytes, altTexts[index]);

        var hashtags = ReadStringList(form, "hashtags");
        var tagged = ReadGuidList(form, "taggedUserIds");
        var result = await posts.CreateAsync(
            userId,
            NullIfMissing(form, "caption"),
            NullIfMissing(form, "location"),
            hashtags,
            tagged,
            images,
            cancellationToken);
        return result switch
        {
            PostCommandResult.Created created => CreatedAtAction(nameof(Get), new { postId = created.Post.Id }, Written(created.Post)),
            PostCommandResult.Invalid invalid => Validation(invalid.Errors),
            PostCommandResult.TooLarge => TooLarge(),
            PostCommandResult.UnsupportedMedia => ImageProblem(
                StatusCodes.Status415UnsupportedMediaType,
                "The image type is not supported.",
                "Post images must be JPEG or PNG."),
            PostCommandResult.RejectedDimensions => ImageProblem(
                StatusCodes.Status400BadRequest,
                "The image dimensions are not supported.",
                "Use an image no larger than 4096 pixels on an edge."),
            PostCommandResult.CorruptImage => ImageProblem(
                StatusCodes.Status400BadRequest,
                "The image could not be read.",
                "Choose JPEG or PNG images."),
            _ => Unavailable()
        };
    }

    [HttpGet("posts/{postId:guid}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PostView), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid postId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var post = await posts.ReadAsync(postId, CallerOrNull(), cancellationToken);
        if (post is null)
            return MissingPost();
        return Ok(Written(post));
    }

    [HttpGet("users/{userId:guid}/posts")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(FollowPage<PostView>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ListByUser(
        Guid userId, [FromQuery] string? cursor, [FromQuery] int? limit, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!FollowPaging.TryRead(cursor, limit, out var position, out var take, out var errors))
            return Validation(errors);
        var page = await posts.ListByUserAsync(userId, CallerOrNull(), position, take, cancellationToken);
        return page is null ? MissingAccount() : Ok(page);
    }

    [HttpPatch("posts/{postId:guid}")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [ProducesResponseType(typeof(PostView), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status412PreconditionFailed)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status428PreconditionRequired)]
    public async Task<IActionResult> Update(Guid postId, UpdatePostRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!TryGetUserId(out var userId))
            return Unavailable();
        if (!TryReadVersion(Request, out var version))
            return PreconditionRequired();
        if (version.Length == 0)
            return Stale();
        var result = await posts.UpdateAsync(userId, postId, request, version, cancellationToken);
        return result switch
        {
            PostCommandResult.Ok ok => Ok(Written(ok.Post)),
            PostCommandResult.Invalid invalid => Validation(invalid.Errors),
            PostCommandResult.NotFound => MissingPost(),
            PostCommandResult.Stale => Stale(),
            _ => Unavailable()
        };
    }

    [HttpDelete("posts/{postId:guid}")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid postId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!TryGetUserId(out var userId))
            return Unavailable();
        var result = await posts.DeleteAsync(userId, postId, cancellationToken);
        return result switch
        {
            PostCommandResult.Removed => NoContent(),
            PostCommandResult.NotFound => MissingPost(),
            _ => Unavailable()
        };
    }

    [HttpPut("posts/{postId:guid}/archive")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Archive(Guid postId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!TryGetUserId(out var userId))
            return Unavailable();
        var result = await posts.ArchiveAsync(userId, postId, archive: true, cancellationToken);
        return result switch
        {
            PostCommandResult.Removed => NoContent(),
            PostCommandResult.NotFound => MissingPost(),
            PostCommandResult.Conflict => ArchiveConflict(archive: true),
            _ => Unavailable()
        };
    }

    [HttpDelete("posts/{postId:guid}/archive")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Restore(Guid postId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!TryGetUserId(out var userId))
            return Unavailable();
        var result = await posts.ArchiveAsync(userId, postId, archive: false, cancellationToken);
        return result switch
        {
            PostCommandResult.Removed => NoContent(),
            PostCommandResult.NotFound => MissingPost(),
            PostCommandResult.Conflict => ArchiveConflict(archive: false),
            _ => Unavailable()
        };
    }

    private PostView Written(PostView post)
    {
        if (!string.IsNullOrWhiteSpace(post.Version))
            Response.Headers.ETag = $"\"{post.Version}\"";
        return post;
    }

    private Guid? CallerOrNull() => TryGetUserId(out var callerId) ? callerId : null;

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
            return true;
        }
        catch (FormatException)
        {
            version = [];
            return true;
        }
    }

    private static string? NullIfMissing(IFormCollection form, string key)
    {
        if (!form.ContainsKey(key))
            return null;
        var value = form[key].ToString();
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    private static IReadOnlyList<string>? ReadStringList(IFormCollection form, string key)
    {
        if (!form.ContainsKey(key))
            return null;
        var values = form[key].Where(value => value is not null).Select(value => value!).ToList();
        if (values.Count == 1)
        {
            var single = values[0].Trim();
            if (single.StartsWith('[') && single.EndsWith(']'))
            {
                try
                {
                    return JsonSerializer.Deserialize<List<string>>(single, FormJson) ?? [];
                }
                catch (JsonException)
                {
                    return values;
                }
            }
        }

        return values;
    }

    private static IReadOnlyList<Guid>? ReadGuidList(IFormCollection form, string key)
    {
        if (!form.ContainsKey(key))
            return null;
        var values = form[key].Where(value => value is not null).Select(value => value!).ToList();
        if (values.Count == 1)
        {
            var single = values[0].Trim();
            if (single.StartsWith('[') && single.EndsWith(']'))
            {
                try
                {
                    return JsonSerializer.Deserialize<List<Guid>>(single, FormJson) ?? [];
                }
                catch (JsonException)
                {
                    return [];
                }
            }
        }

        var ids = new List<Guid>();
        foreach (var value in values)
        {
            if (Guid.TryParse(value, out var id))
                ids.Add(id);
        }

        return ids;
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

    private IActionResult MissingPost() => Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "Post was not found.",
        detail: "The requested post was not found.");

    private IActionResult MissingAccount() => Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "Account was not found.",
        detail: "The requested account was not found.");

    private IActionResult Unavailable() => Problem(
        statusCode: StatusCodes.Status401Unauthorized,
        title: "Account is not available.",
        detail: "A valid bearer token is required.");

    private IActionResult PreconditionRequired() => Problem(
        statusCode: StatusCodes.Status428PreconditionRequired,
        title: "If-Match is required.",
        detail: "Reload the post before saving it.");

    private IActionResult Stale() => Problem(
        statusCode: StatusCodes.Status412PreconditionFailed,
        title: "The post changed.",
        detail: "Reload the post and try again.");

    private IActionResult TooLarge() => Problem(
        statusCode: StatusCodes.Status413PayloadTooLarge,
        title: "The image is too large.",
        detail: "One or more images are larger than the allowed size.");

    private IActionResult ArchiveConflict(bool archive) => Problem(
        statusCode: StatusCodes.Status409Conflict,
        title: archive ? "The post is already archived." : "The post is not archived.",
        detail: archive ? "Restore it before archiving again." : "Archive it before restoring.");

    private IActionResult ImageProblem(int status, string title, string detail) =>
        Problem(statusCode: status, title: title, detail: detail);
}
