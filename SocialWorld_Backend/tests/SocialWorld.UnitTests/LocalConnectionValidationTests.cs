using System;
using Microsoft.Data.SqlClient;
using SocialWorld.Infrastructure.Persistence;
using Xunit;

namespace SocialWorld.UnitTests;

public sealed class LocalConnectionValidationTests
{
    private const string Valid =
        "Server=(localdb)\\MSSQLLocalDB;Database=SocialWorldDb;Integrated Security=true;Encrypt=true;TrustServerCertificate=true";

    [Fact]
    public void Accepts_reviewed_application_target_without_changing_its_identity()
    {
        var result = SqlServerConfiguration.ValidateLocalDevelopmentConnectionString(Valid);
        var parsed = new SqlConnectionStringBuilder(result);
        Assert.Equal(@"(localdb)\MSSQLLocalDB", parsed.DataSource, ignoreCase: true);
        Assert.Equal("SocialWorldDb", parsed.InitialCatalog);
        Assert.True(parsed.IntegratedSecurity);
        Assert.Empty(parsed.AttachDBFilename);
        Assert.False(parsed.UserInstance);
    }

    [Fact]
    public void Accepts_case_variants_of_the_exact_local_instance_with_the_exact_application_catalog()
    {
        var input = "Server=(LOCALDB)\\mssqllocaldb;Database=SocialWorldDb;Integrated Security=SSPI";
        var result = SqlServerConfiguration.ValidateLocalDevelopmentConnectionString(input);
        var parsed = new SqlConnectionStringBuilder(result);
        Assert.Equal("SocialWorldDb", parsed.InitialCatalog);
    }

    [Fact]
    public void Test_catalog_requires_explicit_opt_in()
    {
        var builder = new SqlConnectionStringBuilder(Valid)
        {
            InitialCatalog = "SocialWorld_Tests_0123456789abcdef0123456789abcdef"
        };
        Assert.ThrowsAny<ArgumentException>(() =>
            SqlServerConfiguration.ValidateLocalDevelopmentConnectionString(builder.ConnectionString));
        var accepted = SqlServerConfiguration.ValidateLocalDevelopmentConnectionString(
            builder.ConnectionString, allowTestDatabase: true);
        Assert.Equal(builder.InitialCatalog, new SqlConnectionStringBuilder(accepted).InitialCatalog);
    }

    [Theory]
    [InlineData("master")]
    [InlineData("socialworlddb")]
    [InlineData("SocialWorld_Tests_0123456789abcdef0123456789abcdef\n")]
    [InlineData("tempdb")]
    [InlineData("SocialWorldDb_Backup")]
    [InlineData("SocialWorld_Tests_")]
    [InlineData("SocialWorld_Tests_0123456789abcdef0123456789abcde")]
    [InlineData("SocialWorld_Tests_0123456789abcdef0123456789abcdef0")]
    [InlineData("SocialWorld_Tests_0123456789abcdef0123456789abcdeg")]
    [InlineData("SocialWorld_Tests_0123456789ABCDEF0123456789ABCDEF")]
    [InlineData("SocialWorld_Tests_0123456789abcdef0123456789abcdef_A")]
    public void Rejects_unapproved_or_malformed_catalogs_even_with_test_opt_in(string catalog)
    {
        var builder = new SqlConnectionStringBuilder(Valid) { InitialCatalog = catalog };
        Assert.ThrowsAny<ArgumentException>(() =>
            SqlServerConfiguration.ValidateLocalDevelopmentConnectionString(
                builder.ConnectionString, allowTestDatabase: true));
    }

    [Theory]
    [InlineData("localhost")]
    [InlineData(".")]
    [InlineData(".\\SQLEXPRESS")]
    [InlineData("(localdb)\\OtherInstance")]
    [InlineData("(localdb)\\MSSQLLocalDBExtra")]
    [InlineData("remote.example.test")]
    public void Rejects_every_server_outside_the_exact_allowed_instance(string server)
    {
        var builder = new SqlConnectionStringBuilder(Valid) { DataSource = server };
        Assert.ThrowsAny<ArgumentException>(() =>
            SqlServerConfiguration.ValidateLocalDevelopmentConnectionString(builder.ConnectionString));
    }

    [Fact]
    public void Rejects_attach_database_file()
    {
        var builder = new SqlConnectionStringBuilder(Valid)
        {
            AttachDBFilename = @"C:\unapproved\SocialWorldDb.mdf"
        };
        Assert.ThrowsAny<ArgumentException>(() =>
            SqlServerConfiguration.ValidateLocalDevelopmentConnectionString(builder.ConnectionString));
    }

    [Fact]
    public void Rejects_user_instance_mode()
    {
        var builder = new SqlConnectionStringBuilder(Valid) { UserInstance = true };
        Assert.ThrowsAny<ArgumentException>(() =>
            SqlServerConfiguration.ValidateLocalDevelopmentConnectionString(builder.ConnectionString));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not a connection string")]
    public void Rejects_missing_or_unparseable_targets(string input)
    {
        Assert.ThrowsAny<ArgumentException>(() =>
            SqlServerConfiguration.ValidateLocalDevelopmentConnectionString(input));
    }
}

