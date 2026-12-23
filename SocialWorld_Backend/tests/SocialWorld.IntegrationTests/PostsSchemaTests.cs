using Microsoft.Data.SqlClient;
using Xunit;

namespace SocialWorld.IntegrationTests;

[Collection(SqlServerCollection.Name)]
public sealed class PostsSchemaTests(SqlServerFixture fixture)
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Posts_tables_have_the_reviewed_keys_indexes_and_restrictive_foreign_keys(bool viaEf)
    {
        await using var connection = await fixture.OpenAsync(viaEf);

        Assert.Equal(
            [
                "IX_PostHashtags_HashtagId_PostId",
                "IX_PostMedia_AssetId",
                "IX_Posts_Discovery_CreatedAtUtc_Id",
                "IX_Posts_UserId_CreatedAtUtc",
                "IX_PostUserTags_TaggedUserId",
                "PK_Hashtags",
                "PK_PostHashtags",
                "PK_PostMedia",
                "PK_Posts",
                "PK_PostUserTags",
                "UQ_Hashtags_NormalizedName",
                "UQ_PostMedia_PostId_AssetId",
                "UQ_PostMedia_PostId_Position"
            ],
            await ReadStringsAsync(connection,
                "SELECT i.name FROM sys.indexes i WHERE i.object_id IN (" +
                "OBJECT_ID(N'dbo.Posts'), OBJECT_ID(N'dbo.PostMedia'), OBJECT_ID(N'dbo.Hashtags'), " +
                "OBJECT_ID(N'dbo.PostHashtags'), OBJECT_ID(N'dbo.PostUserTags')) AND i.type > 0 ORDER BY i.name;"));

        Assert.Equal(
            [
                "FK_PostHashtags_Hashtags_HashtagId:NO_ACTION",
                "FK_PostHashtags_Posts_PostId:NO_ACTION",
                "FK_PostMedia_MediaAssets_AssetId:NO_ACTION",
                "FK_PostMedia_Posts_PostId:NO_ACTION",
                "FK_Posts_AspNetUsers_UserId:NO_ACTION",
                "FK_PostUserTags_AspNetUsers_TaggedUserId:NO_ACTION",
                "FK_PostUserTags_Posts_PostId:NO_ACTION"
            ],
            await ReadStringsAsync(connection,
                "SELECT name COLLATE DATABASE_DEFAULT + N':' + delete_referential_action_desc COLLATE DATABASE_DEFAULT " +
                "FROM sys.foreign_keys WHERE parent_object_id IN (" +
                "OBJECT_ID(N'dbo.Posts'), OBJECT_ID(N'dbo.PostMedia'), OBJECT_ID(N'dbo.PostHashtags'), " +
                "OBJECT_ID(N'dbo.PostUserTags')) ORDER BY name;"));

        Assert.Equal(
            [
                "CK_Hashtags_Name", "CK_Hashtags_NormalizedName",
                "CK_PostMedia_AltText", "CK_PostMedia_Position",
                "CK_Posts_ArchiveDelete", "CK_Posts_Caption", "CK_Posts_Kind", "CK_Posts_Location"
            ],
            await ReadStringsAsync(connection,
                "SELECT name FROM sys.check_constraints WHERE parent_object_id IN (" +
                "OBJECT_ID(N'dbo.Posts'), OBJECT_ID(N'dbo.PostMedia'), OBJECT_ID(N'dbo.Hashtags')) ORDER BY name;"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Posts_constraints_reject_invalid_rows(bool viaEf)
    {
        await using var connection = await fixture.OpenAsync(viaEf);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync();
        var userId = Guid.NewGuid();
        var postId = Guid.NewGuid();
        var assetId = Guid.NewGuid();
        await InsertUserAsync(connection, transaction, userId);
        await ExecuteAsync(connection, transaction,
            "INSERT dbo.MediaAssets(Id,OwnerUserId,StorageKey,ContentType,ByteLength,ProcessingStatus,CreatedAtUtc) " +
            "VALUES(@id,@owner,N'posts/test',N'image/png',12,1,SYSUTCDATETIME());",
            ("@id", assetId), ("@owner", userId));
        await ExecuteAsync(connection, transaction,
            "INSERT dbo.Posts(Id,UserId,Kind,CreatedAtUtc,UpdatedAtUtc) VALUES(@id,@user,0,SYSUTCDATETIME(),SYSUTCDATETIME());",
            ("@id", postId), ("@user", userId));

        Assert.Equal(547, await TryAsync(connection, transaction,
            "INSERT dbo.Posts(Id,UserId,Kind,Caption,CreatedAtUtc,UpdatedAtUtc) " +
            "VALUES(@id,@user,2,N'x',SYSUTCDATETIME(),SYSUTCDATETIME());",
            ("@id", Guid.NewGuid()), ("@user", userId)));
        Assert.Equal(547, await TryAsync(connection, transaction,
            "INSERT dbo.Posts(Id,UserId,Kind,Caption,CreatedAtUtc,UpdatedAtUtc) " +
            "VALUES(@id,@user,0,N'',SYSUTCDATETIME(),SYSUTCDATETIME());",
            ("@id", Guid.NewGuid()), ("@user", userId)));
        Assert.Equal(547, await TryAsync(connection, transaction,
            "INSERT dbo.PostMedia(Id,PostId,AssetId,Position,CreatedAtUtc) VALUES(@id,@post,@asset,-1,SYSUTCDATETIME());",
            ("@id", Guid.NewGuid()), ("@post", postId), ("@asset", assetId)));
        var duplicateAsset = await TryAsync(connection, transaction, """
            INSERT dbo.PostMedia(Id,PostId,AssetId,Position,CreatedAtUtc) VALUES(@a,@post,@asset,0,SYSUTCDATETIME());
            INSERT dbo.PostMedia(Id,PostId,AssetId,Position,CreatedAtUtc) VALUES(@b,@post,@asset,1,SYSUTCDATETIME());
            """,
            ("@a", Guid.NewGuid()), ("@b", Guid.NewGuid()), ("@post", postId), ("@asset", assetId));
        Assert.True(duplicateAsset is 2601 or 2627, $"Expected unique violation, got {duplicateAsset}.");
        Assert.Equal(547, await TryAsync(connection, transaction,
            "DELETE dbo.AspNetUsers WHERE Id = @user;", ("@user", userId)));

        await transaction.RollbackAsync();
    }

    private static async Task InsertUserAsync(SqlConnection connection, SqlTransaction transaction, Guid userId)
    {
        var name = "p" + userId.ToString("N")[..20];
        await ExecuteAsync(connection, transaction,
            "INSERT dbo.AspNetUsers(Id,UserName,NormalizedUserName,Email,NormalizedEmail,EmailConfirmed," +
            "PasswordHash,SecurityStamp,ConcurrencyStamp,PhoneNumberConfirmed,TwoFactorEnabled,LockoutEnabled," +
            "AccessFailedCount,DisplayName,CreatedAtUtc,IsSuspended) VALUES(@id,@name,UPPER(@name)," +
            "@email,UPPER(@email),1,N'x',N'y',N'z',0,0,1,0,N'Posts Schema',SYSUTCDATETIME(),0);",
            ("@id", userId), ("@name", name), ("@email", name + "@example.test"));
    }

    private static async Task ExecuteAsync(
        SqlConnection connection, SqlTransaction transaction, string sql, params (string Name, object Value)[] values)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        foreach (var (name, value) in values)
            command.Parameters.AddWithValue(name, value);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<int> TryAsync(
        SqlConnection connection, SqlTransaction transaction, string sql, params (string Name, object Value)[] values)
    {
        try
        {
            await ExecuteAsync(connection, transaction, sql, values);
            return 0;
        }
        catch (SqlException exception)
        {
            return exception.Number;
        }
    }

    private static async Task<IReadOnlyList<string>> ReadStringsAsync(SqlConnection connection, string sql)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        var values = new List<string>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            values.Add(reader.GetString(0));
        return values;
    }
}
