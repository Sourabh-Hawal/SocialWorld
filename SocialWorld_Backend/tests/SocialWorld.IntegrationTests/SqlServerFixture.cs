using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SocialWorld.Infrastructure.Persistence;
using Xunit;

namespace SocialWorld.IntegrationTests;

[CollectionDefinition("SQL Server account foundation", DisableParallelization = true)]
public sealed class SqlServerCollection : ICollectionFixture<SqlServerFixture>
{
    public const string Name = "SQL Server account foundation";
}

/// <summary>Creates only isolated local databases; never migrates or deletes SocialWorldDb.</summary>
public sealed class SqlServerFixture : IAsyncLifetime
{
    private const string DefaultConnection =
        "Server=(localdb)\\MSSQLLocalDB;Database=SocialWorldDb;Integrated Security=true;Encrypt=true;TrustServerCertificate=true";
    private static readonly Regex SafeName = new(
        @"\ASocialWorld_Tests_[0-9a-f]{32}\z", RegexOptions.CultureInvariant);
    private readonly List<TestDatabase> ownedDatabases = [];
    private TestDatabase? efDatabase;
    private TestDatabase? scriptDatabase;

    public string BackendRoot { get; } = FindBackendRoot();

    public TestDatabase Database(bool viaEf) =>
        (viaEf ? efDatabase : scriptDatabase)
        ?? throw new InvalidOperationException("The integration fixture has not initialized.");

    public SocialWorldDbContext CreateContext(bool viaEf) =>
        new(SqlServerConfiguration.CreateOptions(Database(viaEf).ConnectionString));

    public async Task InitializeAsync()
    {
        var requested = Environment.GetEnvironmentVariable("SOCIALWORLD_CONNECTION_STRING");
        var validated = SqlServerConfiguration.ValidateLocalDevelopmentConnectionString(
            string.IsNullOrWhiteSpace(requested) ? DefaultConnection : requested);
        var source = new SqlConnectionStringBuilder(validated);
        GuardServer(source);
        RequireScript("02-full-schema.sql");
        RequireScript("03-seed-roles.sql");

        try
        {
            efDatabase = await CreateDatabaseAsync(source);
            scriptDatabase = await CreateDatabaseAsync(source);
            await using (var context = CreateContext(true))
            {
                await context.Database.MigrateAsync();
            }
            await RunScriptAsync(false, "02-full-schema.sql");

            foreach (var viaEf in new[] { true, false })
            {
                await RunScriptAsync(viaEf, "03-seed-roles.sql");
                await using var connection = await OpenAsync(viaEf);
                await using var command = connection.CreateCommand();
                command.CommandText = "SELECT COUNT(*) FROM dbo.AspNetUsers;";
                Assert.Equal(0, Convert.ToInt32(await command.ExecuteScalarAsync()));
            }
        }
        catch
        {
            await DisposeAsync();
            throw;
        }
    }

    public async Task<SqlConnection> OpenAsync(bool viaEf)
    {
        var database = Database(viaEf);
        GuardDatabase(database);
        var connection = new SqlConnection(database.ConnectionString);
        try
        {
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = "SET XACT_ABORT OFF; SELECT DB_NAME();";
            var actual = Convert.ToString(await command.ExecuteScalarAsync());
            if (!string.Equals(actual, database.Name, StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Refusing to operate on an unexpected database.");
            }
            return connection;
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }

    public async Task RunScriptAsync(bool viaEf, string fileName)
    {
        var script = await File.ReadAllTextAsync(RequireScript(fileName));
        // Generated migrations have GO separators; SqlCommand cannot execute GO itself.
        // These scripts must use the selected connection, never switch to the application DB.
        if (Regex.IsMatch(script, @"^\s*USE\s+", RegexOptions.Multiline | RegexOptions.IgnoreCase))
        {
            throw new InvalidOperationException("Installation scripts must not switch databases.");
        }
        await using var connection = await OpenAsync(viaEf);
        foreach (var batch in Regex.Split(script, @"^\s*GO\s*$",
                     RegexOptions.Multiline | RegexOptions.IgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(batch))
            {
                continue;
            }
            await using var command = connection.CreateCommand();
            command.CommandText = batch;
            command.CommandTimeout = 120;
            await command.ExecuteNonQueryAsync();
        }
    }

    public async Task DisposeAsync()
    {
        var failures = new List<Exception>();
        foreach (var database in ownedDatabases.ToArray())
        {
            try
            {
                GuardDatabase(database);
                using (var pooledConnection = new SqlConnection(database.ConnectionString))
                {
                    SqlConnection.ClearPool(pooledConnection);
                }
                var master = new SqlConnectionStringBuilder(database.ConnectionString)
                {
                    InitialCatalog = "master"
                };
                await using var connection = new SqlConnection(master.ConnectionString);
                await connection.OpenAsync();
                await using var command = connection.CreateCommand();
                // Name is generated internally, checked by the exact regex, and owned by this fixture.
                command.CommandText =
                    $"IF DB_ID(N'{database.Name}') IS NOT NULL BEGIN " +
                    $"ALTER DATABASE [{database.Name}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; " +
                    $"DROP DATABASE [{database.Name}]; END;";
                command.CommandTimeout = 120;
                await command.ExecuteNonQueryAsync();
                ownedDatabases.Remove(database);
            }
            catch (Exception exception)
            {
                failures.Add(exception);
            }
        }
        if (failures.Count != 0)
        {
            throw new AggregateException("An owned integration database could not be cleaned up.", failures);
        }
    }

    private async Task<TestDatabase> CreateDatabaseAsync(SqlConnectionStringBuilder source)
    {
        var name = "SocialWorld_Tests_" + Guid.NewGuid().ToString("N");
        var builder = new SqlConnectionStringBuilder(source.ConnectionString) { InitialCatalog = name };
        var validated = SqlServerConfiguration.ValidateLocalDevelopmentConnectionString(
            builder.ConnectionString, allowTestDatabase: true);
        var database = new TestDatabase(name, validated);
        GuardDatabase(database);
        var master = new SqlConnectionStringBuilder(validated) { InitialCatalog = "master" };
        await using var connection = new SqlConnection(master.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = $"CREATE DATABASE [{name}];";
        command.CommandTimeout = 120;
        await command.ExecuteNonQueryAsync();
        ownedDatabases.Add(database);
        return database;
    }

    private string RequireScript(string name)
    {
        var path = Path.Combine(BackendRoot, "database", name);
        if (!File.Exists(path))
        {
            throw new InvalidOperationException(
                $"Required installation artifact is missing: {name}. Generate reviewed migrations/scripts before running integration tests.");
        }
        return path;
    }

    private static void GuardDatabase(TestDatabase database)
    {
        var builder = new SqlConnectionStringBuilder(database.ConnectionString);
        GuardServer(builder);
        if (!SafeName.IsMatch(database.Name) ||
            !string.Equals(builder.InitialCatalog, database.Name, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Only exact isolated test database names are permitted.");
        }
    }

    private static void GuardServer(SqlConnectionStringBuilder builder)
    {
        if (!string.Equals(builder.DataSource, @"(localdb)\MSSQLLocalDB",
                StringComparison.OrdinalIgnoreCase) ||
            !builder.IntegratedSecurity ||
            !string.IsNullOrEmpty(builder.AttachDBFilename) ||
            builder.UserInstance)
        {
            throw new InvalidOperationException("Integration tests require the guarded Windows-authenticated LocalDB instance.");
        }
    }

    private static string FindBackendRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory);
             directory is not null;
             directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "global.json")) &&
                Directory.Exists(Path.Combine(directory.FullName, "docs")))
            {
                return directory.FullName;
            }
        }
        throw new InvalidOperationException("Cannot find the SocialWorld backend root.");
    }
}

public sealed record TestDatabase(string Name, string ConnectionString);

