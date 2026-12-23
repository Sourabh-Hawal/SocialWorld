using Microsoft.Data.SqlClient;
using Xunit;

namespace SocialWorld.IntegrationTests;

[Collection(SqlServerCollection.Name)]
public sealed class ReelsSchemaTests(SqlServerFixture fixture)
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Reel_views_have_the_reviewed_keys_indexes_and_restrictive_foreign_keys(bool viaEf)
    {
        await using var connection = await fixture.OpenAsync(viaEf);
        Assert.Equal(["IX_ReelViews_PostId_ViewedAtUtc", "IX_ReelViews_ViewerId", "PK_ReelViews"],
            await ReadAsync(connection, "SELECT i.name FROM sys.indexes i WHERE i.object_id=OBJECT_ID(N'dbo.ReelViews') AND i.type > 0 ORDER BY i.name;"));
        Assert.Equal(["FK_ReelViews_AspNetUsers_ViewerId:NO_ACTION", "FK_ReelViews_Posts_PostId:NO_ACTION"],
            await ReadAsync(connection, "SELECT name COLLATE DATABASE_DEFAULT + N':' + delete_referential_action_desc COLLATE DATABASE_DEFAULT FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.ReelViews') ORDER BY name;"));
        Assert.Equal(["ReelViews.PostId:uniqueidentifier:16:0:0", "ReelViews.ViewerId:uniqueidentifier:16:0:0", "ReelViews.ViewedAtUtc:datetime2:8:7:0"],
            await ReadAsync(connection, "SELECT t.name + N'.' + c.name + N':' + TYPE_NAME(c.user_type_id) + N':' + CAST(c.max_length AS nvarchar(10)) + N':' + CAST(c.scale AS nvarchar(3)) + N':' + CAST(c.is_nullable AS nvarchar(1)) FROM sys.tables t JOIN sys.columns c ON c.object_id=t.object_id WHERE t.name=N'ReelViews' ORDER BY c.column_id;"));
    }

    private static async Task<IReadOnlyList<string>> ReadAsync(SqlConnection connection, string sql)
    {
        await using var command = connection.CreateCommand(); command.CommandText = sql;
        var values = new List<string>(); await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync()) values.Add(reader.GetString(0));
        return values;
    }
}
