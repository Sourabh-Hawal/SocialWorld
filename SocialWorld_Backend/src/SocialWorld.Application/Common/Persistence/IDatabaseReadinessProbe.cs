namespace SocialWorld.Application.Common.Persistence;

/// <summary>Checks whether the deployed database can serve the application without changing it.</summary>
public interface IDatabaseReadinessProbe
{
    Task<bool> IsReadyAsync(CancellationToken cancellationToken);
}
