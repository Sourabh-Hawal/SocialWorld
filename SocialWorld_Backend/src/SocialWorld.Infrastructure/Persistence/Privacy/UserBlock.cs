using SocialWorld.Infrastructure.Identity;

namespace SocialWorld.Infrastructure.Persistence.Privacy;

/// <summary>A directed block. Access is denied in both directions while the row exists.</summary>
public sealed class UserBlock
{
    public Guid BlockerId { get; set; }
    public Guid BlockedId { get; set; }
    public DateTime CreatedAtUtc { get; set; }

    public ApplicationUser Blocker { get; set; } = null!;
    public ApplicationUser Blocked { get; set; } = null!;
}
