using System.Data;
using Microsoft.Data.SqlClient;
using Xunit;

namespace SocialWorld.IntegrationTests;

[Collection(SqlServerCollection.Name)]
public sealed class ProfileSchemaTests(SqlServerFixture fixture)
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Profile_tables_have_the_reviewed_keys_and_column_types(bool viaEf)
    {
        await using var connection = await fixture.OpenAsync(viaEf);
        var indexes = await ReadStringsAsync(connection,
            "SELECT name FROM sys.indexes WHERE name IN (" +
            "N'UQ_UserProfiles_AvatarAssetId', N'UQ_MediaAssets_StorageKey', N'IX_MediaAssets_OwnerUserId', " +
            "N'AK_MediaAssets_Id_OwnerUserId') ORDER BY name;");
        Assert.Equal(
            ["AK_MediaAssets_Id_OwnerUserId", "IX_MediaAssets_OwnerUserId", "UQ_MediaAssets_StorageKey", "UQ_UserProfiles_AvatarAssetId"],
            indexes);

        await using var filter = Command(connection,
            "SELECT is_unique, has_filter FROM sys.indexes WHERE name=N'UQ_UserProfiles_AvatarAssetId';");
        await using var filterReader = await filter.ExecuteReaderAsync();
        Assert.True(await filterReader.ReadAsync());
        Assert.True(filterReader.GetBoolean(0));
        Assert.True(filterReader.GetBoolean(1));
        await filterReader.DisposeAsync();

        var foreignKeys = await ReadStringsAsync(connection,
            "SELECT name FROM sys.foreign_keys WHERE name IN (" +
            "N'FK_UserProfiles_AspNetUsers_UserId', N'FK_UserProfiles_MediaAssets_Avatar', " +
            "N'FK_MediaAssets_AspNetUsers_OwnerUserId') ORDER BY name;");
        Assert.Equal(3, foreignKeys.Length);

        var checks = await ReadStringsAsync(connection,
            "SELECT name FROM sys.check_constraints WHERE name LIKE N'CK_UserProfiles%' OR name LIKE N'CK_MediaAssets%' ORDER BY name;");
        Assert.Equal(
            [
                "CK_MediaAssets_ByteLength", "CK_MediaAssets_ContentType", "CK_MediaAssets_Duration",
                "CK_MediaAssets_Height", "CK_MediaAssets_Status", "CK_MediaAssets_StorageKey", "CK_MediaAssets_Width",
                "CK_UserProfiles_Bio", "CK_UserProfiles_Location", "CK_UserProfiles_Website"
            ],
            checks);

        await using var columns = Command(connection,
            "SELECT t.name + N'.' + c.name, TYPE_NAME(c.user_type_id), c.max_length, c.precision, c.scale " +
            "FROM sys.tables t JOIN sys.columns c ON c.object_id=t.object_id " +
            "WHERE t.name IN (N'UserProfiles', N'MediaAssets');");
        await using var reader = await columns.ExecuteReaderAsync();
        var observed = new Dictionary<string, (string Type, short Length, byte Precision, byte Scale)>(StringComparer.Ordinal);
        while (await reader.ReadAsync())
        {
            observed[reader.GetString(0)] = (reader.GetString(1), reader.GetInt16(2), reader.GetByte(3), reader.GetByte(4));
        }

        Assert.Equal(("nvarchar", (short)1000, (byte)0, (byte)0), observed["UserProfiles.Bio"]);
        Assert.Equal(("nvarchar", (short)4096, (byte)0, (byte)0), observed["UserProfiles.Website"]);
        Assert.Equal(("nvarchar", (short)200, (byte)0, (byte)0), observed["UserProfiles.Location"]);
        Assert.Equal("timestamp", observed["UserProfiles.RowVersion"].Type);
        Assert.Equal(("bigint", (short)8, (byte)19, (byte)0), observed["MediaAssets.ByteLength"]);
        Assert.Equal(("nvarchar", (short)520, (byte)0, (byte)0), observed["MediaAssets.StorageKey"]);
        Assert.Equal(("tinyint", (short)1, (byte)3, (byte)0), observed["MediaAssets.ProcessingStatus"]);
        Assert.Equal(("decimal", (short)5, (byte)8, (byte)2), observed["MediaAssets.DurationSeconds"]);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Profile_checks_reject_invalid_rows_and_keep_avatar_ownership(bool viaEf)
    {
        await using var connection = await fixture.OpenAsync(viaEf);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync();
        var ownerId = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        var assetId = Guid.NewGuid();
        await InsertUserAsync(connection, transaction, ownerId);
        await InsertUserAsync(connection, transaction, otherId);
        await InsertAssetAsync(connection, transaction, assetId, ownerId, $"avatars/{ownerId:N}/{assetId:N}");
        await ExecuteAsync(connection, transaction,
            "INSERT dbo.UserProfiles(UserId) VALUES(@user);", ("@user", ownerId));

        Assert.Equal(547, await TryAsync(connection, transaction,
            "UPDATE dbo.UserProfiles SET Bio=N'' WHERE UserId=@user;", ("@user", ownerId)));
        Assert.Equal(547, await TryAsync(connection, transaction,
            "INSERT dbo.MediaAssets(Id,OwnerUserId,StorageKey,ContentType,ByteLength) VALUES(@id,@owner,@key,N'image/png',0);",
            ("@id", Guid.NewGuid()), ("@owner", ownerId), ("@key", $"avatars/{Guid.NewGuid():N}/{Guid.NewGuid():N}")));
        Assert.Equal(547, await TryAsync(connection, transaction,
            "INSERT dbo.MediaAssets(Id,OwnerUserId,StorageKey,ContentType,ByteLength,Width) VALUES(@id,@owner,@key,N'image/png',1,0);",
            ("@id", Guid.NewGuid()), ("@owner", ownerId), ("@key", $"avatars/{Guid.NewGuid():N}/{Guid.NewGuid():N}")));
        Assert.Equal(547, await TryAsync(connection, transaction,
            "INSERT dbo.MediaAssets(Id,OwnerUserId,StorageKey,ContentType,ByteLength,DurationSeconds) VALUES(@id,@owner,@key,N'image/png',1,-1);",
            ("@id", Guid.NewGuid()), ("@owner", ownerId), ("@key", $"avatars/{Guid.NewGuid():N}/{Guid.NewGuid():N}")));
        Assert.Equal(547, await TryAsync(connection, transaction,
            "INSERT dbo.MediaAssets(Id,OwnerUserId,StorageKey,ContentType,ByteLength,ProcessingStatus) VALUES(@id,@owner,@key,N'image/png',1,9);",
            ("@id", Guid.NewGuid()), ("@owner", ownerId), ("@key", $"avatars/{Guid.NewGuid():N}/{Guid.NewGuid():N}")));
        Assert.Equal(547, await TryAsync(connection, transaction,
            "INSERT dbo.UserProfiles(UserId,AvatarAssetId) VALUES(@user,@asset);",
            ("@user", otherId), ("@asset", assetId)));
        Assert.Equal(547, await TryAsync(connection, transaction,
            "INSERT dbo.UserProfiles(UserId) VALUES(@user);", ("@user", Guid.NewGuid())));
        Assert.Equal(2601, await TryAsync(connection, transaction,
            "INSERT dbo.MediaAssets(Id,OwnerUserId,StorageKey,ContentType,ByteLength) VALUES(@id,@owner,@key,N'image/png',1);",
            ("@id", Guid.NewGuid()), ("@owner", ownerId), ("@key", $"avatars/{ownerId:N}/{assetId:N}")));

        await transaction.RollbackAsync();
    }

    private static async Task InsertUserAsync(SqlConnection connection, SqlTransaction transaction, Guid userId)
    {
        var name = "p" + userId.ToString("N")[..20];
        await ExecuteAsync(connection, transaction,
            "INSERT dbo.AspNetUsers(Id,UserName,NormalizedUserName,Email,NormalizedEmail,DisplayName,SecurityStamp,ConcurrencyStamp) " +
            "VALUES(@id,@username,@normalizedUsername,@email,@normalizedEmail,N'Profile fixture',@security,@concurrency);",
            ("@id", userId),
            ("@username", name),
            ("@normalizedUsername", name.ToUpperInvariant()),
            ("@email", name + "@example.test"),
            ("@normalizedEmail", (name + "@example.test").ToUpperInvariant()),
            ("@security", Guid.NewGuid().ToString("N")),
            ("@concurrency", Guid.NewGuid().ToString("N")));
    }

    private static async Task InsertAssetAsync(
        SqlConnection connection, SqlTransaction transaction, Guid assetId, Guid ownerId, string key)
    {
        await ExecuteAsync(connection, transaction,
            "INSERT dbo.MediaAssets(Id,OwnerUserId,StorageKey,ContentType,ByteLength,Width,Height) " +
            "VALUES(@id,@owner,@key,N'image/png',4,1,1);",
            ("@id", assetId), ("@owner", ownerId), ("@key", key));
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
