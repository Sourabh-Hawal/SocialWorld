namespace SocialWorld.Application.Profiles;

public interface IUserProfileProvisioner
{
    Task CreateEmptyAsync(Guid userId, CancellationToken cancellationToken);
    Task DeleteIfExistsAsync(Guid userId, CancellationToken cancellationToken);
}
