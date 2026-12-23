namespace SocialWorld.Api.Privacy;

public sealed class UpdateSettingsRequest
{
    public bool? IsPrivate { get; set; }
    public string? Theme { get; set; }
}

public sealed record SettingsView(bool IsPrivate, string Theme, string Version);

public sealed record BlockedAccountItem(Guid UserId, string Username, string DisplayName, DateTime BlockedAtUtc);
