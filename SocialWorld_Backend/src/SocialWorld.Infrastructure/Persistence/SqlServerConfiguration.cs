using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace SocialWorld.Infrastructure.Persistence;

public static partial class SqlServerConfiguration
{
    public const string DefaultConnectionString =
        @"Server=(localdb)\MSSQLLocalDB;Database=SocialWorldDb;Integrated Security=true;Encrypt=true;TrustServerCertificate=true";

    /// <summary>Configuration is reusable for a later full SQL Server host.</summary>
    public static DbContextOptions<SocialWorldDbContext> CreateOptions(string connectionString)
        => new DbContextOptionsBuilder<SocialWorldDbContext>()
            .UseSqlServer(connectionString, sql => sql.UseCompatibilityLevel(160))
            .Options;

    /// <summary>Write tooling is deliberately restricted to the selected local instance.</summary>
    public static string ValidateLocalDevelopmentConnectionString(
        string connectionString, bool allowTestDatabase = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        if (connectionString.Contains('\r') || connectionString.Contains('\n'))
            throw new ArgumentException("Connection strings cannot contain newline characters.", nameof(connectionString));
        var parsed = new SqlConnectionStringBuilder(connectionString);
        if (!string.Equals(parsed.DataSource, @"(localdb)\MSSQLLocalDB",
                StringComparison.OrdinalIgnoreCase)
            || !parsed.IntegratedSecurity
            || parsed.AttachDBFilename.Length != 0
            || parsed.UserInstance
            || parsed.UserID.Length != 0
            || parsed.Password.Length != 0)
        {
            throw new ArgumentException("Database tooling requires the selected Windows-authenticated LocalDB instance.");
        }

        var isDevelopment = string.Equals(parsed.InitialCatalog, "SocialWorldDb", StringComparison.Ordinal);
        var isTest = allowTestDatabase && TestDatabaseName().IsMatch(parsed.InitialCatalog);
        if (!isDevelopment && !isTest)
            throw new ArgumentException("Only SocialWorldDb or an explicitly permitted isolated test database is allowed.");
        return parsed.ConnectionString;
    }

    [GeneratedRegex(@"\ASocialWorld_Tests_[0-9a-f]{32}\z", RegexOptions.CultureInvariant)]
    private static partial Regex TestDatabaseName();
}
