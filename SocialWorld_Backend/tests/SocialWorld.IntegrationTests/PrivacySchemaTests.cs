using Microsoft.Data.SqlClient;
using Xunit;

namespace SocialWorld.IntegrationTests;

[Collection(SqlServerCollection.Name)]
public sealed class PrivacySchemaTests(SqlServerFixture fixture)
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Block_table_and_theme_column_have_the_reviewed_constraints(bool viaEf)
    {
        await using var connection = await fixture.OpenAsync(viaEf);
        Assert.Equal(
            ["IX_UserBlocks_BlockedId_BlockerId", "IX_UserBlocks_BlockerId_CreatedAtUtc", "PK_UserBlocks"],
            await ReadStringsAsync(connection,
                "SELECT i.name FROM sys.indexes i WHERE i.object_id = OBJECT_ID(N'dbo.UserBlocks') AND i.type > 0 ORDER BY i.name;"));

        Assert.Equal(
            ["FK_UserBlocks_AspNetUsers_BlockedId:NO_ACTION", "FK_UserBlocks_AspNetUsers_BlockerId:NO_ACTION"],
            await ReadStringsAsync(connection,
                "SELECT name COLLATE DATABASE_DEFAULT + N':' + delete_referential_action_desc COLLATE DATABASE_DEFAULT " +
                "FROM sys.foreign_keys WHERE parent_object_id = OBJECT_ID(N'dbo.UserBlocks') ORDER BY name;"));

        Assert.Equal(
            ["CK_UserBlocks_NotSelf", "CK_UserSettings_Theme"],
            await ReadStringsAsync(connection,
                "SELECT name FROM sys.check_constraints WHERE name IN (N'CK_UserBlocks_NotSelf', N'CK_UserSettings_Theme') ORDER BY name;"));

        Assert.Equal(
            ["DF_UserBlocks_CreatedAtUtc", "DF_UserSettings_Theme"],
            await ReadStringsAsync(connection,
                "SELECT name FROM sys.default_constraints WHERE name IN (N'DF_UserBlocks_CreatedAtUtc', N'DF_UserSettings_Theme') " +
                "AND is_system_named = 0 ORDER BY name;"));

        Assert.Equal(
            [
                "UserBlocks.BlockerId:uniqueidentifier:0:0", "UserBlocks.BlockedId:uniqueidentifier:0:0",
                "UserBlocks.CreatedAtUtc:datetime2:7:0", "UserSettings.Theme:nvarchar:0:0"
            ],
            await ReadStringsAsync(connection,
                "SELECT t.name COLLATE DATABASE_DEFAULT + N'.' + c.name COLLATE DATABASE_DEFAULT + N':' + " +
                "TYPE_NAME(c.user_type_id) COLLATE DATABASE_DEFAULT + N':' + CAST(c.scale AS nvarchar(3)) + N':' + " +
                "CAST(c.is_nullable AS nvarchar(1)) FROM sys.tables t JOIN sys.columns c ON c.object_id = t.object_id " +
                "WHERE t.name = N'UserBlocks' OR (t.name = N'UserSettings' AND c.name = N'Theme') ORDER BY t.name, c.column_id;"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Block_and_theme_constraints_reject_invalid_rows(bool viaEf)
    {
        await using var connection = await fixture.OpenAsync(viaEf);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync();
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        await InsertUserAsync(connection, transaction, first);
        await InsertUserAsync(connection, transaction, second);

        await ExecuteAsync(connection, transaction,
            "INSERT dbo.UserBlocks(BlockerId,BlockedId) VALUES(@a,@b);", ("@a", first), ("@b", second));
        await ExecuteAsync(connection, transaction,
            "INSERT dbo.UserBlocks(BlockerId,BlockedId) VALUES(@b,@a);", ("@a", first), ("@b", second));
        await ExecuteAsync(connection, transaction, "INSERT dbo.UserSettings(UserId) VALUES(@a);", ("@a", first));

        Assert.Equal(547, await TryAsync(connection, transaction,
            "INSERT dbo.UserBlocks(BlockerId,BlockedId) VALUES(@a,@a);", ("@a", first)));
        Assert.Equal(2627, await TryAsync(connection, transaction,
            "INSERT dbo.UserBlocks(BlockerId,BlockedId) VALUES(@a,@b);", ("@a", first), ("@b", second)));
        Assert.Equal(547, await TryAsync(connection, transaction,
            "INSERT dbo.UserBlocks(BlockerId,BlockedId) VALUES(@a,@missing);", ("@a", first), ("@missing", Guid.NewGuid())));
        Assert.Equal(547, await TryAsync(connection, transaction,
            "UPDATE dbo.UserSettings SET Theme = N'blue' WHERE UserId = @a;", ("@a", first)));
        Assert.Equal(515, await TryAsync(connection, transaction,
            "UPDATE dbo.UserSettings SET Theme = NULL WHERE UserId = @a;", ("@a", first)));
        Assert.Equal(547, await TryAsync(connection, transaction,
            "DELETE dbo.AspNetUsers WHERE Id = @b;", ("@b", second)));

        await using var defaults = connection.CreateCommand();
        defaults.Transaction = transaction;
        defaults.CommandText =
            "SELECT (SELECT Theme FROM dbo.UserSettings WHERE UserId = @a), " +
            "(SELECT CASE WHEN CreatedAtUtc > DATEADD(MINUTE,-5,SYSUTCDATETIME()) THEN 1 ELSE 0 END " +
            "FROM dbo.UserBlocks WHERE BlockerId = @a AND BlockedId = @b);";
        defaults.Parameters.AddWithValue("@a", first);
        defaults.Parameters.AddWithValue("@b", second);
        await using (var reader = await defaults.ExecuteReaderAsync())
        {
            Assert.True(await reader.ReadAsync());
            Assert.Equal("system", reader.GetString(0));
            Assert.Equal(1, reader.GetInt32(1));
        }

        await transaction.RollbackAsync();
    }

    private static async Task InsertUserAsync(SqlConnection connection, SqlTransaction transaction, Guid userId)
    {
        var name = "b" + userId.ToString("N")[..20];
        await ExecuteAsync(connection, transaction,
            "INSERT dbo.AspNetUsers(Id,UserName,NormalizedUserName,Email,NormalizedEmail,DisplayName,SecurityStamp,ConcurrencyStamp) " +
            "VALUES(@id,@username,@normalizedUsername,@email,@normalizedEmail,N'Block fixture',@security,@concurrency);",
            ("@id", userId),
            ("@username", name),
            ("@normalizedUsername", name.ToUpperInvariant()),
            ("@email", name + "@example.test"),
            ("@normalizedEmail", (name + "@example.test").ToUpperInvariant()),
            ("@security", Guid.NewGuid().ToString("N")),
            ("@concurrency", Guid.NewGuid().ToString("N")));
    }

    private static async Task<int> TryAsync(
        SqlConnection connection, SqlTransaction transaction, string sql, params (string Name, object Value)[] parameters)
    {
        try
        {
            await ExecuteAsync(connection, transaction, sql, parameters);
            return 0;
        }
        catch (SqlException exception)
        {
            return exception.Number;
        }
    }

    private static async Task ExecuteAsync(
        SqlConnection connection, SqlTransaction transaction, string sql, params (string Name, object Value)[] parameters)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Transaction = transaction;
        foreach (var parameter in parameters)
            command.Parameters.AddWithValue(parameter.Name, parameter.Value);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<string[]> ReadStringsAsync(SqlConnection connection, string sql)
    {
        var values = new List<string>();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            values.Add(reader.GetString(0));
        return values.ToArray();
    }
}
