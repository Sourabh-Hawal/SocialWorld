using SocialWorld.Infrastructure.Identity;

namespace SocialWorld.Infrastructure.Persistence.Follows;

public sealed class UserFollow
{
    public Guid FollowerId { get; set; }
    public Guid FollowedId { get; set; }
    public DateTime CreatedAtUtc { get; set; }

    public ApplicationUser Follower { get; set; } = null!;
    public ApplicationUser Followed { get; set; } = null!;
}
