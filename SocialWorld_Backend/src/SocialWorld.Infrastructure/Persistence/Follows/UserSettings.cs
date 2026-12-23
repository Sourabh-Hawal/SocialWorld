using SocialWorld.Infrastructure.Identity;

namespace SocialWorld.Infrastructure.Persistence.Follows;

/// <summary>An account without a row is public and uses the system theme.</summary>
public sealed class UserSettings
{
    public const string SystemTheme = "system";
    public static readonly string[] Themes = [SystemTheme, "light", "dark"];

    public Guid UserId { get; set; }
    public bool IsPrivate { get; set; }
    public string Theme { get; set; } = SystemTheme;
    public DateTime UpdatedAtUtc { get; set; }
    public byte[] RowVersion { get; set; } = [];

    public ApplicationUser User { get; set; } = null!;
}
