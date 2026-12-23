using Microsoft.Data.SqlClient;
using Xunit;

namespace SocialWorld.IntegrationTests;

/// <summary>SQL-level checks for the additive Phase 16 story schema.</summary>
[Collection(SqlServerCollection.Name)]
public sealed class StoriesSchemaTests(SqlServerFixture fixture)
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Story_tables_have_the_reviewed_keys_indexes_and_restrictive_foreign_keys(bool viaEf)
    {
        await using var connection = await fixture.OpenAsync(viaEf);

        Assert.Equal(
            [
                "IX_Stories_ExpiresAtUtc_CreatedAtUtc_Id",
                "IX_Stories_UserId_CreatedAtUtc_Id",
                "IX_StoryMedia_AssetId",
                "IX_StoryViews_ViewerId_ViewedAtUtc_StoryId",
                "PK_Stories",
                "PK_StoryMedia",
                "PK_StoryViews",
                "UQ_StoryMedia_StoryId_AssetId",
                "UQ_StoryMedia_StoryId_Position"
            ],
            await ReadStringsAsync(connection,
                "SELECT i.name FROM sys.indexes i WHERE i.object_id IN (" +
                "OBJECT_ID(N'dbo.Stories'), OBJECT_ID(N'dbo.StoryMedia'), OBJECT_ID(N'dbo.StoryViews')) " +
                "AND i.type > 0 AND i.name IS NOT NULL ORDER BY i.name;"));

        Assert.Equal(
            [
                "CK_Stories_DeleteExpiry",
                "CK_Stories_Expiry",
                "CK_StoryMedia_Position"
            ],
            await ReadStringsAsync(connection,
                "SELECT name FROM sys.check_constraints WHERE parent_object_id IN (" +
                "OBJECT_ID(N'dbo.Stories'), OBJECT_ID(N'dbo.StoryMedia')) ORDER BY name;"));

        Assert.Equal(
            [
                "FK_Stories_AspNetUsers_UserId:NO_ACTION",
                "FK_StoryMedia_MediaAssets_AssetId:NO_ACTION",
                "FK_StoryMedia_Stories_StoryId:NO_ACTION",
                "FK_StoryViews_AspNetUsers_ViewerId:NO_ACTION",
                "FK_StoryViews_Stories_StoryId:NO_ACTION"
            ],
            await ReadStringsAsync(connection,
                "SELECT name COLLATE DATABASE_DEFAULT + N':' + delete_referential_action_desc COLLATE DATABASE_DEFAULT " +
                "FROM sys.foreign_keys WHERE parent_object_id IN (" +
                "OBJECT_ID(N'dbo.Stories'), OBJECT_ID(N'dbo.StoryMedia'), OBJECT_ID(N'dbo.StoryViews')) " +
                "ORDER BY name;"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Story_columns_are_utc_and_constraints_reject_invalid_rows(bool viaEf)
    {
        await using var connection = await fixture.OpenAsync(viaEf);
        var columns = await ReadStringsAsync(connection,
            "SELECT t.name COLLATE DATABASE_DEFAULT + N'.' + c.name COLLATE DATABASE_DEFAULT + N':' + " +
            "TYPE_NAME(c.user_type_id) COLLATE DATABASE_DEFAULT + N':' + CAST(c.max_length AS nvarchar(10)) + N':' + " +
            "CAST(c.scale AS nvarchar(3)) + N':' + CAST(c.is_nullable AS nvarchar(1)) " +
            "FROM sys.tables t JOIN sys.columns c ON c.object_id=t.object_id " +
            "WHERE t.name IN (N'Stories',N'StoryMedia',N'StoryViews') " +
            "AND c.name IN (N'UserId',N'CreatedAtUtc',N'ExpiresAtUtc',N'DeletedAtUtc',N'StoryId',N'AssetId',N'Position',N'ViewedAtUtc',N'ViewerId') " +
            "ORDER BY t.name,c.column_id;");

        Assert.Contains("Stories.CreatedAtUtc:datetime2:8:7:0", columns);
        Assert.Contains("Stories.ExpiresAtUtc:datetime2:8:7:0", columns);
        Assert.Contains("Stories.DeletedAtUtc:datetime2:8:7:1", columns);
        Assert.Contains("StoryMedia.Position:int:4:0:0", columns);
        Assert.Contains("StoryMedia.CreatedAtUtc:datetime2:8:7:0", columns);
        Assert.Contains("StoryViews.ViewedAtUtc:datetime2:8:7:0", columns);

        var defaults = await ReadStringsAsync(connection,
            "SELECT dc.name FROM sys.default_constraints dc JOIN sys.tables t ON t.object_id=dc.parent_object_id " +
            "WHERE t.name IN (N'Stories',N'StoryMedia',N'StoryViews') AND dc.is_system_named=0 ORDER BY dc.name;");
        Assert.Contains("DF_Stories_CreatedAtUtc", defaults);
        Assert.Contains("DF_Stories_ExpiresAtUtc", defaults);
        Assert.Contains("DF_StoryMedia_CreatedAtUtc", defaults);
        Assert.Contains("DF_StoryViews_ViewedAtUtc", defaults);

        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync();
        var owner = Guid.NewGuid();
        var asset = Guid.NewGuid();
        var story = Guid.NewGuid();
        await InsertUserAsync(connection, transaction, owner);
        await ExecuteAsync(connection, transaction,
            "INSERT dbo.MediaAssets(Id,OwnerUserId,StorageKey,ContentType,ByteLength,ProcessingStatus,CreatedAtUtc) " +
            "VALUES(@id,@owner,N'stories/schema-test',N'image/png',12,1,SYSUTCDATETIME());",
            ("@id", asset), ("@owner", owner));
        await ExecuteAsync(connection, transaction,
            "INSERT dbo.Stories(Id,UserId,CreatedAtUtc,ExpiresAtUtc) VALUES(@id,@owner,@created,@expires);",
            ("@id", story), ("@owner", owner), ("@created", DateTime.UtcNow.AddHours(-1)),
            ("@expires", DateTime.UtcNow.AddHours(23)));

        Assert.Equal(547, await TryAsync(connection, transaction,
            "INSERT dbo.Stories(Id,UserId,CreatedAtUtc,ExpiresAtUtc) VALUES(@id,@owner,@created,@expires);",
            ("@id", Guid.NewGuid()), ("@owner", owner), ("@created", DateTime.UtcNow),
            ("@expires", DateTime.UtcNow.AddMinutes(-1))));
        Assert.Equal(547, await TryAsync(connection, transaction,
            "INSERT dbo.StoryMedia(Id,StoryId,AssetId,Position,CreatedAtUtc) VALUES(@id,@story,@asset,-1,SYSUTCDATETIME());",
            ("@id", Guid.NewGuid()), ("@story", story), ("@asset", asset)));
        await ExecuteAsync(connection, transaction,
            "INSERT dbo.StoryMedia(Id,StoryId,AssetId,Position,CreatedAtUtc) VALUES(@id,@story,@asset,0,SYSUTCDATETIME());",
            ("@id", Guid.NewGuid()), ("@story", story), ("@asset", asset));
        Assert.True((await TryAsync(connection, transaction,
            "INSERT dbo.StoryMedia(Id,StoryId,AssetId,Position,CreatedAtUtc) VALUES(@id,@story,@asset,1,SYSUTCDATETIME());",
            ("@id", Guid.NewGuid()), ("@story", story), ("@asset", asset))) is 2601 or 2627);

        var viewer = Guid.NewGuid();
        await InsertUserAsync(connection, transaction, viewer);
        await ExecuteAsync(connection, transaction,
            "INSERT dbo.StoryViews(StoryId,ViewerId,ViewedAtUtc) VALUES(@story,@viewer,SYSUTCDATETIME());",
            ("@story", story), ("@viewer", viewer));
        Assert.True((await TryAsync(connection, transaction,
            "INSERT dbo.StoryViews(StoryId,ViewerId,ViewedAtUtc) VALUES(@story,@viewer,SYSUTCDATETIME());",
            ("@story", story), ("@viewer", viewer))) is 2601 or 2627);
        Assert.Equal(547, await TryAsync(connection, transaction,
            "DELETE dbo.AspNetUsers WHERE Id=@owner;", ("@owner", owner)));

        await transaction.RollbackAsync();
    }

    private static async Task InsertUserAsync(SqlConnection connection, SqlTransaction transaction, Guid userId)
    {
        var name = "s" + userId.ToString("N")[..20];
        await ExecuteAsync(connection, transaction,
            "INSERT dbo.AspNetUsers(Id,UserName,NormalizedUserName,Email,NormalizedEmail,EmailConfirmed," +
            "PasswordHash,SecurityStamp,ConcurrencyStamp,PhoneNumberConfirmed,TwoFactorEnabled,LockoutEnabled," +
            "AccessFailedCount,DisplayName,CreatedAtUtc,IsSuspended) VALUES(@id,@name,UPPER(@name)," +
            "@email,UPPER(@email),1,N'x',N'y',N'z',0,0,1,0,N'Stories Schema',SYSUTCDATETIME(),0);",
            ("@id", userId), ("@name", name), ("@email", name + "@example.test"));
    }

    private static async Task ExecuteAsync(SqlConnection connection, SqlTransaction transaction, string sql,
        params (string Name, object Value)[] values)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        foreach (var (name, value) in values)
            command.Parameters.AddWithValue(name, value);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<int> TryAsync(SqlConnection connection, SqlTransaction transaction, string sql,
        params (string Name, object Value)[] values)
    {
        try { await ExecuteAsync(connection, transaction, sql, values); return 0; }
        catch (SqlException exception) { return exception.Number; }
    }

    private static async Task<IReadOnlyList<string>> ReadStringsAsync(SqlConnection connection, string sql)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        var values = new List<string>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync()) values.Add(reader.GetString(0));
        return values;
    }
}
