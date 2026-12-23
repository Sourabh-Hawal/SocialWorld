using SocialWorld.Infrastructure.Identity;

namespace SocialWorld.Infrastructure.Persistence.Authentication;

/// <summary>Server-authoritative browser/API session used for revocation checks.</summary>
public sealed class AuthSession
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime AbsoluteExpiresAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
    public byte[] RowVersion { get; set; } = [];

    public ApplicationUser User { get; set; } = null!;
    public ICollection<RefreshToken> RefreshTokens { get; } = new List<RefreshToken>();
}
