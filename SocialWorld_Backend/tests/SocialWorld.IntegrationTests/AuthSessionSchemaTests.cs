using System.Data;
using System.Security.Cryptography;
using Microsoft.Data.SqlClient;
using Xunit;

namespace SocialWorld.IntegrationTests;

[Collection(SqlServerCollection.Name)]
public sealed class AuthSessionSchemaTests(SqlServerFixture fixture)
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Session_schema_has_hash_rowversion_and_lookup_contract(bool viaEf)
    {
        await using var connection = await fixture.OpenAsync(viaEf);
        await using var command = Command(connection, null,
            "SELECT t.name+N'.'+c.name,TYPE_NAME(c.user_type_id),c.max_length,CASE WHEN c.system_type_id=189 THEN 1 ELSE 0 END " +
            "FROM sys.tables t JOIN sys.columns c ON c.object_id=t.object_id " +
            "WHERE t.name IN(N'AuthSessions',N'RefreshTokens');");
        await using var reader = await command.ExecuteReaderAsync();
        var observed = new HashSet<string>(StringComparer.Ordinal);
        while (await reader.ReadAsync())
        {
            var name = reader.GetString(0);
            observed.Add(name);
            if (name is "AuthSessions.Id" or "AuthSessions.UserId" or "RefreshTokens.Id" or "RefreshTokens.SessionId")
            {
                Assert.Equal("uniqueidentifier", reader.GetString(1));
                Assert.Equal(16, reader.GetInt16(2));
                Assert.False(Convert.ToBoolean(reader.GetInt32(3)));
            }
            else if (name == "RefreshTokens.TokenHash")
            {
                Assert.Equal("binary", reader.GetString(1));
                Assert.Equal(32, reader.GetInt16(2));
                Assert.False(Convert.ToBoolean(reader.GetInt32(3)));
            }
            else if (name is "AuthSessions.RowVersion" or "RefreshTokens.RowVersion")
            {
                Assert.True(Convert.ToBoolean(reader.GetInt32(3)));
            }
        }

        Assert.Contains("AuthSessions.RowVersion", observed);
        Assert.Contains("RefreshTokens.TokenHash", observed);
        Assert.Contains("RefreshTokens.RowVersion", observed);
        await reader.DisposeAsync();
        await command.DisposeAsync();

        var indexes = await ReadStringsAsync(connection,
            "SELECT name FROM sys.indexes WHERE object_id IN(OBJECT_ID(N'dbo.AuthSessions'),OBJECT_ID(N'dbo.RefreshTokens')) " +
            "AND name IN(N'IX_AuthSessions_UserId_Active',N'IX_AuthSessions_AbsoluteExpiresAtUtc'," +
            "N'IX_RefreshTokens_FamilyId',N'IX_RefreshTokens_SessionId_CreatedAtUtc'," +
            "N'UQ_RefreshTokens_TokenHash',N'UQ_RefreshTokens_ReplacedById') ORDER BY name;");
        Assert.Equal(6, indexes.Length);

        await using var foreignKeys = Command(connection, null,
            "SELECT COUNT(*) FROM sys.foreign_keys WHERE parent_object_id IN(OBJECT_ID(N'dbo.AuthSessions'),OBJECT_ID(N'dbo.RefreshTokens'));");
        Assert.Equal(3, Convert.ToInt32(await foreignKeys.ExecuteScalarAsync()));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Session_schema_enforces_expiry_foreign_key_and_single_use_rules(bool viaEf)
    {
        await using var connection = await fixture.OpenAsync(viaEf);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync();
        var userId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        var firstTokenId = Guid.NewGuid();
        var replacementTokenId = Guid.NewGuid();
        var invalidSessionId = Guid.NewGuid();
        var now = DateTime.UtcNow.AddMinutes(-1);

        await ExecuteAsync(connection, transaction,
            "INSERT dbo.AspNetUsers(Id,UserName,NormalizedUserName,Email,NormalizedEmail,DisplayName,SecurityStamp,ConcurrencyStamp) " +
            "VALUES(@id,@username,@normalizedUsername,@email,@normalizedEmail,N'Auth fixture',@security,@concurrency);",
            ("@id", userId), ("@username", "auth" + userId.ToString("N")[..20]),
            ("@normalizedUsername", ("AUTH" + userId.ToString("N")[..20]).ToUpperInvariant()),
            ("@email", userId + "@example.test"), ("@normalizedEmail", (userId + "@example.test").ToUpperInvariant()),
            ("@security", Guid.NewGuid().ToString("N")), ("@concurrency", Guid.NewGuid().ToString("N")));

        await AssertSqlFailureAsync([547], () => ExecuteAsync(connection, transaction,
            "INSERT dbo.AuthSessions(Id,UserId,CreatedAtUtc,AbsoluteExpiresAtUtc) VALUES(@id,@user,@created,@expires);",
            ("@id", invalidSessionId), ("@user", userId), ("@created", now), ("@expires", now.AddMinutes(-1))));

        await ExecuteAsync(connection, transaction,
            "INSERT dbo.AuthSessions(Id,UserId,CreatedAtUtc,AbsoluteExpiresAtUtc) VALUES(@id,@user,@created,@expires);",
            ("@id", sessionId), ("@user", userId), ("@created", now), ("@expires", now.AddDays(30)));

        var firstHash = RandomNumberGenerator.GetBytes(32);
        var replacementHash = RandomNumberGenerator.GetBytes(32);
        await ExecuteAsync(connection, transaction,
            "INSERT dbo.RefreshTokens(Id,SessionId,TokenHash,FamilyId,CreatedAtUtc,ExpiresAtUtc) " +
            "VALUES(@id,@session,@hash,@family,@created,@expires);",
            ("@id", firstTokenId), ("@session", sessionId), ("@hash", firstHash), ("@family", sessionId),
            ("@created", now), ("@expires", now.AddDays(7)));
        await ExecuteAsync(connection, transaction,
            "INSERT dbo.RefreshTokens(Id,SessionId,TokenHash,FamilyId,CreatedAtUtc,ExpiresAtUtc) " +
            "VALUES(@id,@session,@hash,@family,@created,@expires);",
            ("@id", replacementTokenId), ("@session", sessionId), ("@hash", replacementHash), ("@family", sessionId),
            ("@created", now.AddMinutes(1)), ("@expires", now.AddDays(7)));
        await ExecuteAsync(connection, transaction,
            "UPDATE dbo.RefreshTokens SET ReplacedById=@replacement,UsedAtUtc=@used WHERE Id=@id;",
            ("@replacement", replacementTokenId), ("@used", now.AddMinutes(2)), ("@id", firstTokenId));

        await AssertSqlFailureAsync([2601, 2627], () => ExecuteAsync(connection, transaction,
            "INSERT dbo.RefreshTokens(Id,SessionId,TokenHash,FamilyId,CreatedAtUtc,ExpiresAtUtc,ReplacedById) " +
            "VALUES(@id,@session,@hash,@family,@created,@expires,@replacement);",
            ("@id", Guid.NewGuid()), ("@session", sessionId), ("@hash", RandomNumberGenerator.GetBytes(32)),
            ("@family", sessionId), ("@created", now), ("@expires", now.AddDays(7)), ("@replacement", replacementTokenId)));
        await AssertSqlFailureAsync([2601, 2627], () => ExecuteAsync(connection, transaction,
            "INSERT dbo.RefreshTokens(Id,SessionId,TokenHash,FamilyId,CreatedAtUtc,ExpiresAtUtc) " +
            "VALUES(@id,@session,@hash,@family,@created,@expires);",
            ("@id", Guid.NewGuid()), ("@session", sessionId), ("@hash", firstHash), ("@family", sessionId),
            ("@created", now), ("@expires", now.AddDays(7))));
        var selfReplacementId = Guid.NewGuid();
        await AssertSqlFailureAsync([547], () => ExecuteAsync(connection, transaction,
            "INSERT dbo.RefreshTokens(Id,SessionId,TokenHash,FamilyId,CreatedAtUtc,ExpiresAtUtc,ReplacedById) " +
            "VALUES(@id,@session,@hash,@family,@created,@expires,@replacement);",
            ("@id", selfReplacementId), ("@session", sessionId), ("@hash", RandomNumberGenerator.GetBytes(32)),
            ("@family", sessionId), ("@created", now), ("@expires", now.AddDays(7)), ("@replacement", selfReplacementId)));

        await AssertSqlFailureAsync([547], () => ExecuteAsync(connection, transaction,
            "DELETE dbo.AspNetUsers WHERE Id=@id;", ("@id", userId)));
        await transaction.RollbackAsync();
    }

    private static SqlCommand Command(SqlConnection connection, SqlTransaction? transaction, string sql)
    {
        var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        command.CommandTimeout = 60;
        return command;
    }

    private static SqlCommand Command(SqlConnection connection, SqlTransaction? transaction, string sql,
        params (string Name, object? Value)[] values)
    {
        var command = Command(connection, transaction, sql);
        foreach (var (name, value) in values)
        {
            if (value is byte[] bytes)
            {
                command.Parameters.Add(name, SqlDbType.Binary, 32).Value = bytes;
            }
            else
            {
                command.Parameters.AddWithValue(name, value ?? DBNull.Value);
            }
        }
        return command;
    }

    private static async Task ExecuteAsync(SqlConnection connection, SqlTransaction? transaction,
        string sql, params (string Name, object? Value)[] values)
    {
        await using var command = Command(connection, transaction, sql, values);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<string[]> ReadStringsAsync(SqlConnection connection, string sql)
    {
        await using var command = Command(connection, null, sql);
        await using var reader = await command.ExecuteReaderAsync();
        var values = new List<string>();
        while (await reader.ReadAsync()) values.Add(reader.GetString(0));
        return values.ToArray();
    }

    private static async Task AssertSqlFailureAsync(int[] expectedNumbers, Func<Task> operation)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(operation);
        Assert.True(exception.Errors.Cast<SqlError>().Any(error => expectedNumbers.Contains(error.Number)),
            $"Expected SQL error {string.Join('/', expectedNumbers)}; got {string.Join(',', exception.Errors.Cast<SqlError>().Select(error => error.Number))}.");
    }
}
