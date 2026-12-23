using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SocialWorld.Api.Follows;
using SocialWorld.Infrastructure.Persistence.Moderation;

namespace SocialWorld.Api.Moderation;

[ApiController]
[Route("api")]
public sealed class ReportsController(ReportService reports, ReportPaging paging) : ControllerBase
{
    [HttpPost("reports")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public async Task<IActionResult> Create(CreateReportRequest request, CancellationToken ct)
    {
        if (!TryUser(out var userId)) return Unauthorized();
        return (await reports.CreateAsync(userId, request, ct)) switch
        {
            ReportCommandResult.Created created => Created($"/api/reports/{created.Receipt.Id:D}", created.Receipt),
            ReportCommandResult.Invalid invalid => Validation(invalid.Errors),
            ReportCommandResult.Duplicate => Problem(statusCode: 409, title: "This target is already reported.", detail: "Wait for the existing report to be reviewed."),
            ReportCommandResult.NotFound => MissingTarget(),
            _ => Unavailable()
        };
    }

    [HttpGet("moderation/reports")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "Moderator,Admin")]
    public async Task<IActionResult> List([FromQuery] string? cursor, [FromQuery] int? limit, [FromQuery] byte? status, CancellationToken ct)
    {
        if (!TryUser(out var userId)) return Unavailable();
        if (status is not null && status > ReportStatus.Dismissed) return Validation(new Dictionary<string, string[]> { ["status"] = ["Status must be pending, resolved or dismissed."] });
        if (!paging.TryRead(cursor, limit, userId, status, out var position, out var take, out var errors)) return Validation(errors);
        var page = await reports.ListAsync(userId, status, position, take, ct);
        return page is null ? Unavailable() : Ok(page);
    }

    [HttpPost("moderation/reports/{id:guid}/actions")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "Moderator,Admin")]
    public async Task<IActionResult> Act(Guid id, ModerationActionRequest request, CancellationToken ct)
    {
        if (!TryUser(out var userId)) return Unavailable();
        if (!Request.Headers.TryGetValue("If-Match", out var values) || values.Count == 0) return Problem(statusCode: 428, title: "If-Match is required.", detail: "Reload the report before recording a moderation action.");
        var text = values.ToString().Trim().Trim('"');
        byte[] version; try { version = Convert.FromBase64String(text); } catch (FormatException) { version = []; }
        return (await reports.ActAsync(userId, id, request, version, HttpContext.TraceIdentifier, ct)) switch
        {
            ReportCommandResult.Actioned action => Ok(action.Action),
            ReportCommandResult.Invalid invalid => Validation(invalid.Errors),
            ReportCommandResult.NotFound => NotFound(),
            ReportCommandResult.Conflict => Problem(statusCode: 409, title: "The report is already closed.", detail: "Only pending reports can receive an action."),
            ReportCommandResult.Stale => Problem(statusCode: 412, title: "The report changed.", detail: "Reload the report and try again."),
            _ => Unavailable()
        };
    }

    private bool TryUser(out Guid id) => Guid.TryParse(User.FindFirst("sub")?.Value, out id) && id != Guid.Empty;
    private IActionResult Validation(IReadOnlyDictionary<string, string[]> errors) => BadRequest(new ValidationProblemDetails(errors.ToDictionary(item => item.Key, item => item.Value)));
    private IActionResult MissingTarget() => Problem(statusCode: 404, title: "The report target was not found.", detail: "Only currently visible active content can be reported.");
    private IActionResult Unavailable() => Problem(statusCode: 401, title: "Account is not available.", detail: "A valid bearer token is required.");
}
