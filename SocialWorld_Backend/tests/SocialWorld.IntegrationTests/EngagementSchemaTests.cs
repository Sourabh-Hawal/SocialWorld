using Microsoft.Data.SqlClient;
using Xunit;

namespace SocialWorld.IntegrationTests;

[Collection(SqlServerCollection.Name)]
public sealed class EngagementSchemaTests(SqlServerFixture fixture)
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Both_install_paths_have_composite_keys_thread_fk_rowversion_and_query_indexes(bool viaEf)
    {
        await using var connection = await fixture.OpenAsync(viaEf);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT COUNT(*) FROM sys.foreign_keys
            WHERE parent_object_id IN (OBJECT_ID(N'dbo.PostLikes'),OBJECT_ID(N'dbo.SavedPosts'),OBJECT_ID(N'dbo.Comments'),OBJECT_ID(N'dbo.CommentLikes'))
              AND delete_referential_action_desc=N'NO_ACTION' AND is_disabled=0 AND is_not_trusted=0;
            """;
        Assert.Equal(9, Convert.ToInt32(await command.ExecuteScalarAsync()));
        command.CommandText = """
            SELECT COUNT(*) FROM sys.foreign_key_columns
            WHERE constraint_object_id=OBJECT_ID(N'dbo.FK_Comments_Comments_ParentCommentId_PostId');
            """;
        Assert.Equal(2, Convert.ToInt32(await command.ExecuteScalarAsync()));
        command.CommandText = "SELECT TYPE_NAME(user_type_id) FROM sys.columns WHERE object_id=OBJECT_ID(N'dbo.Comments') AND name=N'RowVersion';";
        Assert.Equal("timestamp", Convert.ToString(await command.ExecuteScalarAsync()));
        command.CommandText = """
            SELECT COUNT(*) FROM sys.indexes WHERE name IN
              (N'IX_Comments_PostId_CreatedAtUtc_Id',N'IX_PostLikes_PostId_CreatedAtUtc_UserId',N'IX_SavedPosts_UserId_CreatedAtUtc_PostId');
            """;
        Assert.Equal(3, Convert.ToInt32(await command.ExecuteScalarAsync()));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Sql_rejects_duplicate_associations_cross_post_replies_orphans_and_invalid_bodies(bool viaEf)
    {
        await using var db = fixture.CreateContext(viaEf);
        var user = EngagementApiTests.User(); var post = EngagementApiTests.Post(user.Id); var other = EngagementApiTests.Post(user.Id);
        db.Users.Add(user); db.Posts.AddRange(post, other); await db.SaveChangesAsync();
        await using var connection = await fixture.OpenAsync(viaEf);
        await using var tx = (SqlTransaction)await connection.BeginTransactionAsync();
        var parent = Guid.NewGuid();
        await ExecuteAsync(connection, tx, "INSERT dbo.Comments(Id,PostId,UserId,Body) VALUES(@id,@post,@user,N'Parent');", ("@id", parent), ("@post", post.Id), ("@user", user.Id));
        foreach (var sql in new[] {
            "INSERT dbo.PostLikes(PostId,UserId) VALUES(@post,@user);",
            "INSERT dbo.SavedPosts(PostId,UserId) VALUES(@post,@user);",
            "INSERT dbo.CommentLikes(CommentId,UserId) VALUES(@parent,@user);" })
        {
            await ExecuteAsync(connection, tx, sql, ("@post", post.Id), ("@user", user.Id), ("@parent", parent));
            var duplicate = await Assert.ThrowsAsync<SqlException>(() => ExecuteAsync(connection, tx, sql, ("@post", post.Id), ("@user", user.Id), ("@parent", parent)));
            Assert.Contains(duplicate.Number, new[] { 2601, 2627 });
        }
        var crossPost = await Assert.ThrowsAsync<SqlException>(() => ExecuteAsync(connection, tx,
            "INSERT dbo.Comments(Id,PostId,UserId,ParentCommentId,Body) VALUES(@id,@other,@user,@parent,N'Wrong post');",
            ("@id", Guid.NewGuid()), ("@other", other.Id), ("@user", user.Id), ("@parent", parent)));
        Assert.Equal(547, crossPost.Number);
        var empty = await Assert.ThrowsAsync<SqlException>(() => ExecuteAsync(connection, tx,
            "INSERT dbo.Comments(Id,PostId,UserId,Body) VALUES(@id,@post,@user,N'   ');",
            ("@id", Guid.NewGuid()), ("@post", post.Id), ("@user", user.Id)));
        Assert.Equal(547, empty.Number);
        var self = Guid.NewGuid();
        var cycle = await Assert.ThrowsAsync<SqlException>(() => ExecuteAsync(connection, tx,
            "INSERT dbo.Comments(Id,PostId,UserId,ParentCommentId,Body) VALUES(@id,@post,@user,@id,N'Self');",
            ("@id", self), ("@post", post.Id), ("@user", user.Id)));
        Assert.Equal(547, cycle.Number);
        var orphan = await Assert.ThrowsAsync<SqlException>(() => ExecuteAsync(connection, tx,
            "INSERT dbo.PostLikes(PostId,UserId) VALUES(@post,@user);", ("@post", Guid.NewGuid()), ("@user", user.Id)));
        Assert.Equal(547, orphan.Number);
        var parentDelete = await Assert.ThrowsAsync<SqlException>(() => ExecuteAsync(connection, tx,
            "DELETE dbo.Posts WHERE Id=@post;", ("@post", post.Id)));
        Assert.Equal(547, parentDelete.Number);
        await tx.RollbackAsync();
    }

    private static async Task ExecuteAsync(SqlConnection connection, SqlTransaction tx, string sql, params (string Name, object Value)[] values)
    {
        await using var command = connection.CreateCommand(); command.Transaction = tx; command.CommandText = sql;
        foreach (var value in values) command.Parameters.AddWithValue(value.Name, value.Value);
        await command.ExecuteNonQueryAsync();
    }
}
