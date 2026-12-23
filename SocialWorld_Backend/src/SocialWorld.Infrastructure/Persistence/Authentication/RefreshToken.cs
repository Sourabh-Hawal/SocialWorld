namespace SocialWorld.Infrastructure.Persistence.Authentication;

/// <summary>Single-use refresh credential metadata; only a SHA-256 hash is persisted.</summary>
public sealed class RefreshToken
{
    public Guid Id { get; set; }
    public Guid SessionId { get; set; }
    public byte[] TokenHash { get; set; } = [];
    public Guid FamilyId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? UsedAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
    public Guid? ReplacedById { get; set; }
    public byte[] RowVersion { get; set; } = [];

    public AuthSession Session { get; set; } = null!;
    public RefreshToken? ReplacedBy { get; set; }
    public ICollection<RefreshToken> Replacements { get; } = new List<RefreshToken>();
}
