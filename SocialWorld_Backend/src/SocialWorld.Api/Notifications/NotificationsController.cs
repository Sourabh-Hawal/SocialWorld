using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SocialWorld.Api.Follows;

namespace SocialWorld.Api.Notifications;

[ApiController]
[Route("api/notifications")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public sealed class NotificationsController(NotificationService notifications, NotificationPaging paging) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(FollowPage<NotificationView>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> List([FromQuery] string? cursor, [FromQuery] int? limit, CancellationToken ct)
    {
        if (!Caller(out var viewer)) return Unavailable();
        var text = Request.Query.ContainsKey("cursor") ? cursor ?? "" : null;
        if (!paging.TryRead(text, limit, viewer, out var position, out var take, out var errors))
            return Invalid(errors);
        var page = await notifications.ListAsync(viewer, position, take, ct);
        return page is null ? Unavailable() : Ok(page);
    }

    [HttpGet("unread-count")]
    [ProducesResponseType(typeof(UnreadCountView), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> UnreadCount(CancellationToken ct)
    {
        if (!Caller(out var viewer)) return Unavailable();
        var count = await notifications.UnreadCountAsync(viewer, ct);
        return count is null ? Unavailable() : Ok(count);
    }

    [HttpPut("{notificationId:guid}/read")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkRead(Guid notificationId, CancellationToken ct)
    {
        if (!Caller(out var viewer)) return Unavailable();
        var result = await notifications.MarkReadAsync(viewer, notificationId, ct);
        return result switch
        {
            null => Unavailable(),
            false => Problem(statusCode: StatusCodes.Status404NotFound, title: "This notification is unavailable."),
            _ => NoContent()
        };
    }

    [HttpPost("read-all")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> MarkAllRead(CancellationToken ct)
    {
        if (!Caller(out var viewer)) return Unavailable();
        return await notifications.MarkAllReadAsync(viewer, ct) ? NoContent() : Unavailable();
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
