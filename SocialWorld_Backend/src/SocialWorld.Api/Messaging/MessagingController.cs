using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SocialWorld.Api.Follows;

namespace SocialWorld.Api.Messaging;

[ApiController]
[Route("api")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public sealed class MessagingController(MessagingService service, MessagingPaging paging) : ControllerBase
{
    [HttpGet("conversations")]
    [ProducesResponseType(typeof(MessagingPage<ConversationView>), 200)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    public async Task<IActionResult> ListConversations([FromQuery] string? cursor, [FromQuery] int? limit, CancellationToken ct)
    {
        if (!Caller(out var caller)) return UnauthorizedProblem();
        if (!ReadPage(cursor, limit, "conversations", Guid.Empty, caller, out var position, out var take))
            return ValidationProblem(ModelState);
        var page = await service.ListAsync(caller, position, take, ct);
        return page is null ? UnauthorizedProblem() : Ok(page);
    }

    [HttpPost("conversations")]
    [ProducesResponseType(typeof(ConversationView), 201)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 401)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    public async Task<IActionResult> CreateConversation(DirectConversationRequest request, CancellationToken ct)
    {
        if (!Caller(out var caller)) return UnauthorizedProblem();
        if (request.UserId == Guid.Empty) return Invalid("userId", "A target account is required.");
        var result = await service.CreateDirectAsync(caller, request.UserId, ct);
        return result.Status switch
        {
            MessagingStatus.Ok => Created($"/api/conversations/{result.Value!.Id:D}", result.Value),
            MessagingStatus.Self => Invalid("userId", "You cannot start a conversation with yourself."),
            MessagingStatus.Unavailable => UnauthorizedProblem(),
            MessagingStatus.NotFound or MessagingStatus.Blocked => Missing(),
            _ => ConflictProblem()
        };
    }

    [HttpGet("conversations/{conversationId:guid}/messages")]
    [ProducesResponseType(typeof(MessagingPage<MessageView>), 200)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    public async Task<IActionResult> History(Guid conversationId, [FromQuery] string? cursor, [FromQuery] int? limit, CancellationToken ct)
    {
        if (!Caller(out var caller)) return UnauthorizedProblem();
        if (!ReadPage(cursor, limit, $"messages:{conversationId:D}", conversationId, caller, out var position, out var take))
            return ValidationProblem(ModelState);
        var page = await service.HistoryAsync(caller, conversationId, position, take, ct);
        return page is null ? Missing() : Ok(page);
    }

    [HttpPost("conversations/{conversationId:guid}/messages")]
    [ProducesResponseType(typeof(MessageView), 201)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    [ProducesResponseType(typeof(ProblemDetails), 409)]
    public async Task<IActionResult> Send(Guid conversationId, SendMessageRequest request, CancellationToken ct)
    {
        if (!Caller(out var caller)) return UnauthorizedProblem();
        var result = await service.SendAsync(caller, conversationId, request.ClientMessageId, request.Body, ct);
        return result.Status switch
        {
            MessagingStatus.Ok => Created($"/api/conversations/{conversationId:D}/messages/{result.Value!.Id:D}", result.Value),
            MessagingStatus.Invalid => Invalid("body", "Use 1 to 4000 non-whitespace plain-text characters and a non-empty clientMessageId."),
            MessagingStatus.Unavailable => UnauthorizedProblem(),
            MessagingStatus.NotFound or MessagingStatus.Blocked => Missing(),
            _ => ConflictProblem()
        };
    }

    [HttpPut("messages/{messageId:guid}/read")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    public async Task<IActionResult> Read(Guid messageId, CancellationToken ct)
    {
        if (!Caller(out var caller)) return UnauthorizedProblem();
        return (await service.MarkReadAsync(caller, messageId, ct)) switch
        {
            MessagingStatus.Ok => NoContent(),
            MessagingStatus.Unavailable => UnauthorizedProblem(),
            _ => Missing()
        };
    }

    private bool ReadPage(string? cursorText, int? limit, string resource, Guid conversationId, Guid caller,
        out FollowCursor? position, out int take)
    {
        var text = Request.Query.ContainsKey("cursor") ? cursorText ?? string.Empty : null;
        if (paging.TryRead(text, limit, resource, caller, out position, out take, out var errors)) return true;
        foreach (var error in errors)
            foreach (var message in error.Value) ModelState.AddModelError(error.Key, message);
        return false;
    }

    private bool Caller(out Guid caller) => Guid.TryParse(User.FindFirst("sub")?.Value, out caller) && caller != Guid.Empty;
    private ObjectResult UnauthorizedProblem() => Problem(statusCode: 401, title: "Authentication required.");
    private ObjectResult Missing() => Problem(statusCode: 404, title: "This conversation is unavailable.");
    private ObjectResult ConflictProblem() => Problem(statusCode: 409, title: "The message could not be sent. Try again.");
    private ActionResult Invalid(string key, string message) { ModelState.AddModelError(key, message); return ValidationProblem(ModelState); }
}
