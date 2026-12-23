using Microsoft.Data.SqlClient;
using Xunit;

namespace SocialWorld.IntegrationTests;

[Collection(SqlServerCollection.Name)]
public sealed class ModerationSchemaTests(SqlServerFixture fixture)
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Moderation_tables_have_target_integrity_and_restrictive_foreign_keys(bool viaEf)
    {
        await using var connection = await fixture.OpenAsync(viaEf);
        Assert.Equal(["AuditLogs", "ModerationActions", "Reports"], await ReadAsync(connection,
            "SELECT name FROM sys.tables WHERE name IN (N'AuditLogs',N'ModerationActions',N'Reports') ORDER BY name;"));
        Assert.Equal([
            "CK_ModerationActions_ActionType", "CK_Reports_Reason", "CK_Reports_ResolvedAt", "CK_Reports_Status", "CK_Reports_TargetMatch", "CK_Reports_TargetType"
        ], await ReadAsync(connection,
            "SELECT name FROM sys.check_constraints WHERE parent_object_id IN (OBJECT_ID(N'dbo.Reports'),OBJECT_ID(N'dbo.ModerationActions')) ORDER BY name;"));
        Assert.Equal([
            "FK_AuditLogs_AspNetUsers_ActorId:NO_ACTION", "FK_ModerationActions_AspNetUsers_ModeratorId:NO_ACTION", "FK_ModerationActions_Reports_ReportId:NO_ACTION",
            "FK_Reports_AspNetUsers_ReporterId:NO_ACTION", "FK_Reports_AspNetUsers_TargetUserId:NO_ACTION", "FK_Reports_Comments_TargetCommentId:NO_ACTION", "FK_Reports_Posts_TargetPostId:NO_ACTION"
        ], await ReadAsync(connection,
            "SELECT name COLLATE DATABASE_DEFAULT + N':' + delete_referential_action_desc COLLATE DATABASE_DEFAULT FROM sys.foreign_keys WHERE parent_object_id IN (OBJECT_ID(N'dbo.AuditLogs'),OBJECT_ID(N'dbo.Reports'),OBJECT_ID(N'dbo.ModerationActions')) ORDER BY name;"));
    }

    private static async Task<IReadOnlyList<string>> ReadAsync(SqlConnection connection, string sql)
    {
        await using var command = connection.CreateCommand(); command.CommandText = sql;
        var values = new List<string>(); await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync()) values.Add(reader.GetString(0));
        return values;
    }
}
