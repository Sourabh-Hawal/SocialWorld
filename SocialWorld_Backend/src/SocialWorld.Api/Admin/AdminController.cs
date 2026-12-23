using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SocialWorld.Api.Follows;

namespace SocialWorld.Api.Admin;

[ApiController]
[Route("api/admin")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Policy = "AdminOnly")]
public sealed class AdminController(AdminService admins, AdminPaging paging) : ControllerBase
{
    [HttpGet("statistics")]
    public async Task<IActionResult> Statistics(CancellationToken ct)
    {
        if (!TryUser(out var adminId)) return Unauthorized();
        var stats = await admins.StatisticsAsync(adminId, ct);
        return stats is null ? Unauthorized() : Ok(stats);
    }

    [HttpGet("users")]
    public async Task<IActionResult> Users([FromQuery] string? q, [FromQuery] string? cursor, [FromQuery] int? limit, CancellationToken ct)
    {
        if (!TryUser(out var adminId)) return Unauthorized();
        var query = (q ?? string.Empty).Trim();
        if (query.Length > 80) return Validation(new Dictionary<string, string[]> { ["q"] = ["Search text must be 80 characters or fewer."] });
        if (!paging.TryRead(cursor, limit, adminId, query, out var position, out var take, out var errors)) return Validation(errors);
        var page = await admins.UsersAsync(adminId, query, position, take, ct);
        return page is null ? Unauthorized() : Ok(page);
    }

    [HttpPut("users/{id:guid}/suspension")]
    public async Task<IActionResult> Suspend(Guid id, SuspendUserRequest request, CancellationToken ct)
        => await Execute(await admins.SuspendAsync(CurrentUser(), id, request, HttpContext.TraceIdentifier, ct));

    [HttpDelete("users/{id:guid}/suspension")]
    public async Task<IActionResult> Reactivate(Guid id, CancellationToken ct)
        => await Execute(await admins.ReactivateAsync(CurrentUser(), id, HttpContext.TraceIdentifier, ct));

    private async Task<IActionResult> Execute(AdminCommandResult result) => result switch
    {
        AdminCommandResult.Succeeded => NoContent(),
        AdminCommandResult.Invalid invalid => Validation(invalid.Errors),
        AdminCommandResult.NotFound => NotFound(),
        AdminCommandResult.Conflict conflict => Problem(statusCode: 409, title: conflict.Code, detail: conflict.Detail),
        _ => Unauthorized()
    };

    private Guid CurrentUser() => Guid.TryParse(User.FindFirst("sub")?.Value, out var id) ? id : Guid.Empty;
    private bool TryUser(out Guid id) { id = CurrentUser(); return id != Guid.Empty; }
    private IActionResult Validation(IReadOnlyDictionary<string, string[]> errors) => BadRequest(new ValidationProblemDetails(errors.ToDictionary(item => item.Key, item => item.Value)));
}
