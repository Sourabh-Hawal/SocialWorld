using SocialWorld.Infrastructure.Identity;

namespace SocialWorld.Infrastructure.Persistence.Follows;

/// <summary>A pending request only. Approval and decline delete the row.</summary>
public sealed class FollowRequest
{
    public Guid Id { get; set; }
    public Guid RequesterId { get; set; }
    public Guid TargetId { get; set; }
    public DateTime CreatedAtUtc { get; set; }

    public ApplicationUser Requester { get; set; } = null!;
    public ApplicationUser Target { get; set; } = null!;
}
