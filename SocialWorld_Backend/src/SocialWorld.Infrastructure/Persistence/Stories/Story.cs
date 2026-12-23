using SocialWorld.Infrastructure.Identity;
using SocialWorld.Infrastructure.Persistence.Profiles;

namespace SocialWorld.Infrastructure.Persistence.Stories;

/// <summary>A short-lived story owned by one active account.</summary>
public sealed class Story
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? DeletedAtUtc { get; set; }

    public ApplicationUser User { get; set; } = null!;
    public ICollection<StoryMedia> Media { get; set; } = new List<StoryMedia>();
    public ICollection<StoryView> Views { get; set; } = new List<StoryView>();
}

public sealed class StoryMedia
{
    public Guid Id { get; set; }
    public Guid StoryId { get; set; }
    public Guid AssetId { get; set; }
    public int Position { get; set; }
    public DateTime CreatedAtUtc { get; set; }

    public Story Story { get; set; } = null!;
    public MediaAsset Asset { get; set; } = null!;
}

/// <summary>One distinct viewer per story. The composite key prevents duplicate views.</summary>
public sealed class StoryView
{
    public Guid StoryId { get; set; }
    public Guid ViewerId { get; set; }
    public DateTime ViewedAtUtc { get; set; }

    public Story Story { get; set; } = null!;
    public ApplicationUser Viewer { get; set; } = null!;
}
