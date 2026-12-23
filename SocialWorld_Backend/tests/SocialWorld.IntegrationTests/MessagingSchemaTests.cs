using Microsoft.Data.SqlClient;
using Xunit;

namespace SocialWorld.IntegrationTests;

/// <summary>SQL-level checks for the additive Phase 15 conversation schema.</summary>
[Collection(SqlServerCollection.Name)]
public sealed class MessagingSchemaTests(SqlServerFixture fixture)
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Messaging_tables_have_the_reviewed_keys_indexes_and_foreign_keys(bool viaEf)
    {
        await using var connection = await fixture.OpenAsync(viaEf);

        var tables = await ReadStringsAsync(connection,
            "SELECT name FROM sys.tables WHERE name IN (N'Conversations',N'ConversationMembers',N'Messages',N'MessageReadReceipts') ORDER BY name;");
        Assert.Equal(["ConversationMembers", "Conversations", "MessageReadReceipts", "Messages"], tables);

        var indexes = await ReadStringsAsync(connection,
            "SELECT i.name FROM sys.indexes i WHERE i.object_id IN " +
            "(OBJECT_ID(N'dbo.Conversations'),OBJECT_ID(N'dbo.ConversationMembers'),OBJECT_ID(N'dbo.Messages'),OBJECT_ID(N'dbo.MessageReadReceipts')) " +
            "AND i.type > 0 AND i.name IS NOT NULL ORDER BY i.name;");
        Assert.Contains("PK_Conversations", indexes);
        Assert.Contains("UQ_Conversations_DirectPairKey", indexes);
        Assert.Contains("PK_ConversationMembers", indexes);
        Assert.Contains("IX_ConversationMembers_UserId_LeftAtUtc_ConversationId", indexes);
        Assert.Contains("PK_Messages", indexes);
        Assert.Contains("UQ_Messages_SenderId_ClientMessageId", indexes);
        Assert.Contains("IX_Messages_ConversationId_CreatedAtUtc_Id", indexes);
        Assert.Contains("PK_MessageReadReceipts", indexes);
        Assert.Contains("IX_MessageReadReceipts_UserId_ReadAtUtc_MessageId", indexes);

        var checks = await ReadStringsAsync(connection,
            "SELECT name FROM sys.check_constraints WHERE parent_object_id IN " +
            "(OBJECT_ID(N'dbo.Conversations'),OBJECT_ID(N'dbo.Messages')) ORDER BY name;");
        Assert.Contains("CK_Conversations_Kind", checks);
        Assert.Contains("CK_Messages_Body", checks);

        var foreignKeys = await ReadStringsAsync(connection,
            "SELECT fk.name COLLATE DATABASE_DEFAULT + N':' + fk.delete_referential_action_desc COLLATE DATABASE_DEFAULT " +
            "FROM sys.foreign_keys fk WHERE fk.parent_object_id IN " +
            "(OBJECT_ID(N'dbo.ConversationMembers'),OBJECT_ID(N'dbo.Messages'),OBJECT_ID(N'dbo.MessageReadReceipts')) ORDER BY fk.name;");
        Assert.Equal(7, foreignKeys.Length);
        Assert.All(foreignKeys, value => Assert.EndsWith(":NO_ACTION", value, StringComparison.Ordinal));
        Assert.Contains(foreignKeys, value => value.StartsWith("FK_Messages_ConversationMembers", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Messaging_column_types_and_defaults_are_bounded_and_utc(bool viaEf)
    {
        await using var connection = await fixture.OpenAsync(viaEf);
        var columns = await ReadStringsAsync(connection,
            "SELECT t.name COLLATE DATABASE_DEFAULT + N'.' + c.name COLLATE DATABASE_DEFAULT + N':' + " +
            "TYPE_NAME(c.user_type_id) COLLATE DATABASE_DEFAULT + N':' + CAST(c.max_length AS nvarchar(10)) + N':' + " +
            "CAST(c.scale AS nvarchar(3)) + N':' + CAST(c.is_nullable AS nvarchar(1)) " +
            "FROM sys.tables t JOIN sys.columns c ON c.object_id=t.object_id " +
            "WHERE t.name IN (N'Conversations',N'ConversationMembers',N'Messages',N'MessageReadReceipts') " +
            "AND c.name IN (N'Kind',N'DirectPairKey',N'Body',N'ClientMessageId',N'CreatedAtUtc',N'UpdatedAtUtc',N'JoinedAtUtc',N'LeftAtUtc',N'DeletedAtUtc',N'ReadAtUtc') " +
            "ORDER BY t.name,c.column_id;");

        Assert.Contains("Conversations.Kind:tinyint:1:0:0", columns);
        Assert.Contains("Conversations.DirectPairKey:binary:32:0:1", columns);
        Assert.Contains("Messages.Body:nvarchar:8000:0:0", columns);
        Assert.Contains("Messages.ClientMessageId:uniqueidentifier:16:0:0", columns);
        Assert.Contains("Messages.CreatedAtUtc:datetime2:8:7:0", columns);
        Assert.Contains("Messages.DeletedAtUtc:datetime2:8:7:1", columns);
        Assert.Contains("MessageReadReceipts.ReadAtUtc:datetime2:8:7:0", columns);

        var defaults = await ReadStringsAsync(connection,
            "SELECT dc.name FROM sys.default_constraints dc JOIN sys.tables t ON t.object_id=dc.parent_object_id " +
            "WHERE t.name IN (N'Conversations',N'ConversationMembers',N'Messages',N'MessageReadReceipts') " +
            "AND dc.is_system_named=0 ORDER BY dc.name;");
        Assert.Contains("DF_Conversations_CreatedAtUtc", defaults);
        Assert.Contains("DF_Conversations_UpdatedAtUtc", defaults);
        Assert.Contains("DF_ConversationMembers_JoinedAtUtc", defaults);
        Assert.Contains("DF_Messages_CreatedAtUtc", defaults);
        Assert.Contains("DF_MessageReadReceipts_ReadAtUtc", defaults);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Messaging_constraints_reject_invalid_kind_sender_body_and_duplicates(bool viaEf)
    {
        await using var connection = await fixture.OpenAsync(viaEf);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync();
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        await InsertUserAsync(connection, transaction, first);
        await InsertUserAsync(connection, transaction, second);
        var conversation = Guid.NewGuid();
        var pair = Enumerable.Repeat((byte)0x2a, 32).ToArray();
        await ExecuteAsync(connection, transaction,
            "INSERT dbo.Conversations(Id,Kind,DirectPairKey) VALUES(@id,0,@pair);",
            ("@id", conversation), ("@pair", pair));
        await ExecuteAsync(connection, transaction,
            "INSERT dbo.ConversationMembers(ConversationId,UserId) VALUES(@conversation,@user);",
            ("@conversation", conversation), ("@user", first));

        Assert.Equal(547, await TryAsync(connection, transaction,
            "INSERT dbo.Conversations(Id,Kind) VALUES(@id,1);", ("@id", Guid.NewGuid())));
        Assert.Equal(2601, await TryAsync(connection, transaction,
            "INSERT dbo.Conversations(Id,Kind,DirectPairKey) VALUES(@id,0,@pair);",
            ("@id", Guid.NewGuid()), ("@pair", pair)));
        Assert.Equal(547, await TryAsync(connection, transaction,
            "INSERT dbo.Messages(Id,ConversationId,SenderId,ClientMessageId,Body) VALUES(@id,@conversation,@sender,@client,N'   ');",
            ("@id", Guid.NewGuid()), ("@conversation", conversation), ("@sender", first), ("@client", Guid.NewGuid())));
        Assert.Equal(547, await TryAsync(connection, transaction,
            "INSERT dbo.Messages(Id,ConversationId,SenderId,ClientMessageId,Body) VALUES(@id,@conversation,@sender,@client,N'not a member');",
            ("@id", Guid.NewGuid()), ("@conversation", conversation), ("@sender", second), ("@client", Guid.NewGuid())));
        var clientId = Guid.NewGuid();
        await ExecuteAsync(connection, transaction,
            "INSERT dbo.Messages(Id,ConversationId,SenderId,ClientMessageId,Body) VALUES(@id,@conversation,@sender,@client,N'hello');",
            ("@id", Guid.NewGuid()), ("@conversation", conversation), ("@sender", first), ("@client", clientId));
        Assert.Equal(2601, await TryAsync(connection, transaction,
            "INSERT dbo.Messages(Id,ConversationId,SenderId,ClientMessageId,Body) VALUES(@id,@conversation,@sender,@client,N'retry');",
            ("@id", Guid.NewGuid()), ("@conversation", conversation), ("@sender", first), ("@client", clientId)));

        await transaction.RollbackAsync();
    }

    private static async Task InsertUserAsync(SqlConnection connection, SqlTransaction transaction, Guid userId)
    {
        var name = "m" + userId.ToString("N")[..20];
        await ExecuteAsync(connection, transaction,
            "INSERT dbo.AspNetUsers(Id,UserName,NormalizedUserName,Email,NormalizedEmail,DisplayName,SecurityStamp,ConcurrencyStamp) " +
            "VALUES(@id,@username,@normalizedUsername,@email,@normalizedEmail,N'Messaging fixture',@security,@concurrency);",
            ("@id", userId), ("@username", name), ("@normalizedUsername", name.ToUpperInvariant()),
            ("@email", name + "@example.test"), ("@normalizedEmail", (name + "@example.test").ToUpperInvariant()),
            ("@security", Guid.NewGuid().ToString("N")), ("@concurrency", Guid.NewGuid().ToString("N")));
    }

    private static async Task<int> TryAsync(SqlConnection connection, SqlTransaction transaction, string sql,
        params (string Name, object Value)[] parameters)
    {
        try { await ExecuteAsync(connection, transaction, sql, parameters); return 0; }
        catch (SqlException exception) { return exception.Number; }
    }

    private static async Task ExecuteAsync(SqlConnection connection, SqlTransaction transaction, string sql,
        params (string Name, object Value)[] parameters)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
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
        while (await reader.ReadAsync()) values.Add(reader.GetString(0));
        return values.ToArray();
    }
}
