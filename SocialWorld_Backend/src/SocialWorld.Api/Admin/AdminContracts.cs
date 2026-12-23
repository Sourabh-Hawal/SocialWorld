using System.ComponentModel.DataAnnotations;

namespace SocialWorld.Api.Admin;

public sealed record AdminStatisticsDto(
    int TotalUsers,
    int ActiveUsers,
    int SuspendedUsers,
    int TotalPosts,
    int TotalReports,
    int PendingReports);

public sealed record AdminUserView(
    Guid Id,
    string Username,
    string DisplayName,
    string Email,
    DateTime CreatedAtUtc,
    bool IsSuspended,
    IReadOnlyList<string> Roles);

public sealed record AdminUserPage(
    IReadOnlyList<AdminUserView> Items,
    string? NextCursor,
    bool HasMore);

public sealed record SuspendUserRequest(
    [Required, StringLength(500, MinimumLength = 1)] string Reason);

public abstract record AdminCommandResult
{
    private AdminCommandResult() { }
    public sealed record Succeeded : AdminCommandResult;
    public sealed record Invalid(IReadOnlyDictionary<string, string[]> Errors) : AdminCommandResult;
    public sealed record NotFound : AdminCommandResult;
    public sealed record Conflict(string Code, string Detail) : AdminCommandResult;
    public sealed record Unavailable : AdminCommandResult;
}
