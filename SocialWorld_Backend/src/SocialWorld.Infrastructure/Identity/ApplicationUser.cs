using Microsoft.AspNetCore.Identity;

namespace SocialWorld.Infrastructure.Identity;

public sealed class ApplicationUser : IdentityUser<Guid>
{
    public ApplicationUser() => LockoutEnabled = true;

    public string DisplayName { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public bool IsSuspended { get; set; }
}
