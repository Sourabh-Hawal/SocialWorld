using Microsoft.Data.SqlClient;
using Xunit;

namespace SocialWorld.IntegrationTests;

[Collection(SqlServerCollection.Name)]
public sealed class FollowSchemaTests(SqlServerFixture fixture)
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Follow_tables_have_the_reviewed_keys_indexes_and_restrictive_foreign_keys(bool viaEf)
    {
        await using var connection = await fixture.OpenAsync(viaEf);
        var indexes = await ReadStringsAsync(connection,
            "SELECT i.name FROM sys.indexes i JOIN sys.tables t ON t.object_id=i.object_id " +
            "WHERE t.name IN (N'UserFollows', N'FollowRequests', N'UserSettings') AND i.type > 0 ORDER BY i.name;");
        Assert.Equal(
            [
                "IX_FollowRequests_TargetId_CreatedAtUtc", "IX_UserFollows_FollowedId_CreatedAtUtc",
                "IX_UserFollows_FollowerId_CreatedAtUtc", "PK_FollowRequests", "PK_UserFollows", "PK_UserSettings",
                "UQ_FollowRequests_RequesterId_TargetId"
            ],
            indexes);

        var foreignKeys = await ReadStringsAsync(connection,
            "SELECT name COLLATE DATABASE_DEFAULT + N':' + delete_referential_action_desc COLLATE DATABASE_DEFAULT FROM sys.foreign_keys " +
            "WHERE OBJECT_NAME(parent_object_id) IN (N'UserFollows', N'FollowRequests', N'UserSettings') ORDER BY name;");
        Assert.Equal(
            [
                "FK_FollowRequests_AspNetUsers_RequesterId:NO_ACTION", "FK_FollowRequests_AspNetUsers_TargetId:NO_ACTION",
                "FK_UserFollows_AspNetUsers_FollowedId:NO_ACTION", "FK_UserFollows_AspNetUsers_FollowerId:NO_ACTION",
                "FK_UserSettings_AspNetUsers_UserId:NO_ACTION"
            ],
            foreignKeys);

        var checks = await ReadStringsAsync(connection,
            "SELECT name FROM sys.check_constraints WHERE name IN (N'CK_UserFollows_NotSelf', N'CK_FollowRequests_NotSelf') ORDER BY name;");
        Assert.Equal(["CK_FollowRequests_NotSelf", "CK_UserFollows_NotSelf"], checks);

        var defaults = await ReadStringsAsync(connection,
            "SELECT name FROM sys.default_constraints WHERE OBJECT_NAME(parent_object_id) IN " +
            "(N'UserFollows', N'FollowRequests', N'UserSettings') AND is_system_named = 0 ORDER BY name;");
        Assert.Equal(
            [
                "DF_FollowRequests_CreatedAtUtc", "DF_UserFollows_CreatedAtUtc", "DF_UserSettings_IsPrivate",
                "DF_UserSettings_Theme", "DF_UserSettings_UpdatedAtUtc"
            ],
            defaults);

        var columns = await ReadStringsAsync(connection,
            "SELECT t.name COLLATE DATABASE_DEFAULT + N'.' + c.name COLLATE DATABASE_DEFAULT + N':' + " +
            "TYPE_NAME(c.user_type_id) COLLATE DATABASE_DEFAULT + N':' + CAST(c.scale AS nvarchar(3)) " +
            "FROM sys.tables t JOIN sys.columns c ON c.object_id=t.object_id " +
            "WHERE t.name IN (N'UserFollows', N'FollowRequests', N'UserSettings') ORDER BY t.name, c.column_id;");
        Assert.Equal(
            [
                "FollowRequests.Id:uniqueidentifier:0", "FollowRequests.RequesterId:uniqueidentifier:0",
                "FollowRequests.TargetId:uniqueidentifier:0", "FollowRequests.CreatedAtUtc:datetime2:7",
                "UserFollows.FollowerId:uniqueidentifier:0", "UserFollows.FollowedId:uniqueidentifier:0",
                "UserFollows.CreatedAtUtc:datetime2:7",
                "UserSettings.UserId:uniqueidentifier:0", "UserSettings.IsPrivate:bit:0",
                "UserSettings.UpdatedAtUtc:datetime2:7", "UserSettings.RowVersion:timestamp:0",
                "UserSettings.Theme:nvarchar:0"
            ],
            columns);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Follow_constraints_reject_self_duplicate_and_orphan_rows(bool viaEf)
    {
        await using var connection = await fixture.OpenAsync(viaEf);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync();
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        await InsertUserAsync(connection, transaction, first);
        await InsertUserAsync(connection, transaction, second);

        await ExecuteAsync(connection, transaction,
            "INSERT dbo.UserFollows(FollowerId,FollowedId) VALUES(@a,@b);", ("@a", first), ("@b", second));
        await ExecuteAsync(connection, transaction,
            "INSERT dbo.FollowRequests(Id,RequesterId,TargetId) VALUES(@id,@b,@a);",
            ("@id", Guid.NewGuid()), ("@a", first), ("@b", second));
        await ExecuteAsync(connection, transaction, "INSERT dbo.UserSettings(UserId) VALUES(@a);", ("@a", first));

        Assert.Equal(547, await TryAsync(connection, transaction,
            "INSERT dbo.UserFollows(FollowerId,FollowedId) VALUES(@a,@a);", ("@a", first)));
        Assert.Equal(2627, await TryAsync(connection, transaction,
            "INSERT dbo.UserFollows(FollowerId,FollowedId) VALUES(@a,@b);", ("@a", first), ("@b", second)));
        Assert.Equal(547, await TryAsync(connection, transaction,
            "INSERT dbo.UserFollows(FollowerId,FollowedId) VALUES(@a,@missing);", ("@a", first), ("@missing", Guid.NewGuid())));
        Assert.Equal(547, await TryAsync(connection, transaction,
            "INSERT dbo.FollowRequests(Id,RequesterId,TargetId) VALUES(@id,@a,@a);", ("@id", Guid.NewGuid()), ("@a", first)));
        Assert.Equal(2601, await TryAsync(connection, transaction,
            "INSERT dbo.FollowRequests(Id,RequesterId,TargetId) VALUES(@id,@b,@a);",
            ("@id", Guid.NewGuid()), ("@a", first), ("@b", second)));
        Assert.Equal(547, await TryAsync(connection, transaction,
            "INSERT dbo.FollowRequests(Id,RequesterId,TargetId) VALUES(@id,@missing,@a);",
            ("@id", Guid.NewGuid()), ("@a", first), ("@missing", Guid.NewGuid())));
        Assert.Equal(547, await TryAsync(connection, transaction,
            "INSERT dbo.UserSettings(UserId) VALUES(@missing);", ("@missing", Guid.NewGuid())));
        Assert.Equal(547, await TryAsync(connection, transaction,
            "DELETE dbo.AspNetUsers WHERE Id=@b;", ("@b", second)));

        await using var defaults = Command(connection,
            "SELECT IsPrivate, CASE WHEN UpdatedAtUtc > DATEADD(MINUTE,-5,SYSUTCDATETIME()) THEN 1 ELSE 0 END FROM dbo.UserSettings WHERE UserId=@a;");
        defaults.Transaction = transaction;
        defaults.Parameters.AddWithValue("@a", first);
        await using (var reader = await defaults.ExecuteReaderAsync())
        {
            Assert.True(await reader.ReadAsync());
            Assert.False(reader.GetBoolean(0));
            Assert.Equal(1, reader.GetInt32(1));
        }

        await transaction.RollbackAsync();
    }

    private static async Task InsertUserAsync(SqlConnection connection, SqlTransaction transaction, Guid userId)
    {
        var name = "f" + userId.ToString("N")[..20];
        await ExecuteAsync(connection, transaction,
            "INSERT dbo.AspNetUsers(Id,UserName,NormalizedUserName,Email,NormalizedEmail,DisplayName,SecurityStamp,ConcurrencyStamp) " +
            "VALUES(@id,@username,@normalizedUsername,@email,@normalizedEmail,N'Follow fixture',@security,@concurrency);",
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
        await using var command = Command(connection, sql);
        command.Transaction = transaction;
        foreach (var parameter in parameters)
            command.Parameters.AddWithValue(parameter.Name, parameter.Value);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<string[]> ReadStringsAsync(SqlConnection connection, string sql)
    {
        var values = new List<string>();
        await using var command = Command(connection, sql);
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            values.Add(reader.GetString(0));
        return values.ToArray();
    }

    private static SqlCommand Command(SqlConnection connection, string sql)
    {
        var command = connection.CreateCommand();
        command.CommandText = sql;
        return command;
    }
}
