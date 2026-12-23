using Microsoft.EntityFrameworkCore.Design;

namespace SocialWorld.Infrastructure.Persistence;

public sealed class DesignTimeSocialWorldDbContextFactory
    : IDesignTimeDbContextFactory<SocialWorldDbContext>
{
    public SocialWorldDbContext CreateDbContext(string[] args)
    {
        var supplied = Environment.GetEnvironmentVariable("SOCIALWORLD_CONNECTION_STRING");
        var connection = SqlServerConfiguration.ValidateLocalDevelopmentConnectionString(
            string.IsNullOrWhiteSpace(supplied)
                ? SqlServerConfiguration.DefaultConnectionString
                : supplied);
        return new SocialWorldDbContext(SqlServerConfiguration.CreateOptions(connection));
    }
}
