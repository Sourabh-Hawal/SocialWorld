namespace SocialWorld.Api.Profiles;

public sealed class UpdateProfileRequest
{
    public string? DisplayName { get; set; }
    public string? Bio { get; set; }
    public string? Website { get; set; }
    public string? Location { get; set; }
}

public sealed record ProfileView(
    Guid UserId,
    string Username,
    string DisplayName,
    string? Bio,
    string? Website,
    string? Location,
    DateTime JoinedAtUtc,
    int? PostCount,
    int? FollowerCount,
    int? FollowingCount,
    string? AvatarUrl,
    string? Version,
    bool IsPrivate,
    string? Relationship,
    bool IsRestricted);
