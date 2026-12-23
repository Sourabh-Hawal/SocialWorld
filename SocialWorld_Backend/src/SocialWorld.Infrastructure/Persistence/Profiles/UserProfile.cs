using SocialWorld.Infrastructure.Identity;

namespace SocialWorld.Infrastructure.Persistence.Profiles;

public sealed class UserProfile
{
    public Guid UserId { get; set; }
    public string? Bio { get; set; }
    public string? Website { get; set; }
    public string? Location { get; set; }
    public Guid? AvatarAssetId { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public byte[] RowVersion { get; set; } = [];

    public ApplicationUser User { get; set; } = null!;
    public MediaAsset? AvatarAsset { get; set; }
}
