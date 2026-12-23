using SocialWorld.Infrastructure.Identity;
using SocialWorld.Infrastructure.Persistence.Posts;

namespace SocialWorld.Infrastructure.Persistence.Reels;

public sealed class ReelView
{
    public Guid PostId { get; set; }
    public Guid ViewerId { get; set; }
    public DateTime ViewedAtUtc { get; set; }

    public Post Post { get; set; } = null!;
    public ApplicationUser Viewer { get; set; } = null!;
}
