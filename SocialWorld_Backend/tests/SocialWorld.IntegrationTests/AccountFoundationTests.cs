using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SocialWorld.Infrastructure.Identity;
using Xunit;

namespace SocialWorld.IntegrationTests;

[Collection(SqlServerCollection.Name)]
public sealed class AccountFoundationTests(SqlServerFixture fixture)
{
    private static readonly Guid UserRoleId = Guid.Parse("8b5bf53c-55fb-4a02-a3b9-c8d0a1daebd1");
    private static readonly Guid ModeratorRoleId = Guid.Parse("c4d7d2f2-6c82-48b6-bb4c-9a0c20f3f822");
    private static readonly Guid AdminRoleId = Guid.Parse("eab95e8d-f1d4-4705-9d65-caf46ed949c4");

    public static IEnumerable<object[]> ForeignKeyCases()
    {
        foreach (var viaEf in new[] { true, false })
        foreach (var dependency in new[]
                 { "UserClaims", "UserLogins", "UserTokens", "UserRoles.UserId", "UserRoles.RoleId", "RoleClaims" })
        {
            yield return [viaEf, dependency];
        }
    }

    public static IEnumerable<object[]> UniqueFieldCases()
    {
        foreach (var viaEf in new[] { true, false })
        foreach (var field in new[] { "NormalizedUserName", "NormalizedEmail", "NormalizedName" })
        {
            yield return [viaEf, field];
        }
    }

    public static IEnumerable<object[]> InvalidUserValues()
    {
        var invalid = new (string Field, object? Value, int[] Errors)[]
        {
            ("UserName", null, [515]),
            ("UserName", "ab", [547]),
            ("UserName", new string('a', 31), [2628, 8152]),
            ("UserName", "ab-c", [547]),
            ("UserName", "café", [547]),
            ("UserName", "abc ", [547]),
            ("NormalizedUserName", null, [515]),
            ("NormalizedUserName", "AB", [547]),
            ("NormalizedUserName", new string('A', 31), [2628, 8152]),
            ("NormalizedUserName", "ABC-DEF", [547]),
            ("NormalizedUserName", "abc", [547]),
            ("Email", null, [515]),
            ("Email", "", [547]),
            ("Email", "   ", [547]),
            ("Email", new string('e', 257), [2628, 8152]),
            ("NormalizedEmail", null, [515]),
            ("NormalizedEmail", "", [547]),
            ("NormalizedEmail", "   ", [547]),
            ("NormalizedEmail", new string('E', 257), [2628, 8152]),
            ("DisplayName", null, [515]),
            ("DisplayName", "", [547]),
            ("DisplayName", "   ", [547]),
            ("DisplayName", new string('d', 81), [2628, 8152]),
            ("AccessFailedCount", -1, [547])
        };
        foreach (var viaEf in new[] { true, false })
        foreach (var value in invalid)
        {
            yield return [viaEf, value.Field, value.Value!, value.Errors];
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Installed_database_has_the_reviewed_identity_and_session_baseline(bool viaEf)
    {
        await using var connection = await fixture.OpenAsync(viaEf);
        var tables = await ReadStringsAsync(connection, null,
            "SELECT name FROM sys.tables WHERE is_ms_shipped=0 AND SCHEMA_NAME(schema_id)=N'dbo' ORDER BY name;");
        var expected = new[]
        {
            "__EFMigrationsHistory", "AspNetRoleClaims", "AspNetRoles", "AspNetUserClaims",
            "AspNetUserLogins", "AspNetUserRoles", "AspNetUsers", "AspNetUserTokens",
            "AuthSessions", "ConversationMembers", "Conversations", "FollowRequests", "Hashtags", "MediaAssets", "MessageReadReceipts", "Messages", "Notifications", "PostHashtags", "PostMedia",
            "Posts", "PostUserTags", "RefreshTokens", "UserBlocks", "UserFollows", "UserProfiles",
            "UserSettings", "PostLikes", "SavedPosts", "Comments", "CommentLikes", "Stories", "StoryMedia", "StoryViews", "ReelViews", "Reports", "ModerationActions", "AuditLogs"
        };
        Assert.Equal(expected.OrderBy(value => value, StringComparer.Ordinal),
            tables.OrderBy(value => value, StringComparer.Ordinal));

        await using var command = Command(connection, null,
            "SELECT delete_referential_action_desc,is_disabled,is_not_trusted FROM sys.foreign_keys;");
        await using var reader = await command.ExecuteReaderAsync();
        var count = 0;
        while (await reader.ReadAsync())
        {
            count++;
            Assert.Equal("NO_ACTION", reader.GetString(0));
            Assert.False(reader.GetBoolean(1));
            Assert.False(reader.GetBoolean(2));
        }
        Assert.Equal(61, count);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Important_column_types_lengths_and_identity_keys_match_the_contract(bool viaEf)
    {
        await using var connection = await fixture.OpenAsync(viaEf);
        var expected = new Dictionary<string, (string Type, int Length)>
        {
            ["AspNetUsers.Id"] = ("uniqueidentifier", 16),
            ["AspNetRoles.Id"] = ("uniqueidentifier", 16),
            ["AspNetUserRoles.UserId"] = ("uniqueidentifier", 16),
            ["AspNetUserRoles.RoleId"] = ("uniqueidentifier", 16),
            ["AspNetUsers.UserName"] = ("nvarchar", 60),
            ["AspNetUsers.NormalizedUserName"] = ("nvarchar", 60),
            ["AspNetUsers.Email"] = ("nvarchar", 512),
            ["AspNetUsers.NormalizedEmail"] = ("nvarchar", 512),
            ["AspNetUsers.DisplayName"] = ("nvarchar", 160),
            ["AspNetUsers.PhoneNumber"] = ("nvarchar", 512),
            ["AspNetUserLogins.LoginProvider"] = ("nvarchar", 256),
            ["AspNetUserLogins.ProviderKey"] = ("nvarchar", 256),
            ["AspNetUserTokens.LoginProvider"] = ("nvarchar", 256),
            ["AspNetUserTokens.Name"] = ("nvarchar", 256),
            ["AspNetUserClaims.Id"] = ("int", 4),
            ["AspNetRoleClaims.Id"] = ("int", 4)
        };
        await using var command = Command(connection, null,
            "SELECT t.name+N'.'+c.name,TYPE_NAME(c.user_type_id),c.max_length,c.is_identity " +
            "FROM sys.tables t JOIN sys.columns c ON c.object_id=t.object_id WHERE SCHEMA_NAME(t.schema_id)=N'dbo';");
        await using var reader = await command.ExecuteReaderAsync();
        var observed = new HashSet<string>();
        while (await reader.ReadAsync())
        {
            var name = reader.GetString(0);
            if (!expected.TryGetValue(name, out var contract))
            {
                continue;
            }
            observed.Add(name);
            Assert.Equal(contract.Type, reader.GetString(1));
            Assert.Equal(contract.Length, Convert.ToInt32(reader.GetValue(2)));
            if (name is "AspNetUserClaims.Id" or "AspNetRoleClaims.Id")
            {
                Assert.True(reader.GetBoolean(3));
            }
        }
        Assert.Equal(expected.Count, observed.Count);
    }

    [Theory]
    [MemberData(nameof(UniqueFieldCases))]
    public async Task Sql_rejects_duplicate_normalized_keys_on_insert_and_update(bool viaEf, string field)
    {
        await using var connection = await fixture.OpenAsync(viaEf);
        foreach (var updateExisting in new[] { false, true })
        {
            await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync();
            var roles = field == "NormalizedName";
            var table = roles ? "AspNetRoles" : "AspNetUsers";
            var first = roles ? NewRole() : NewUser();
            var second = roles ? NewRole() : NewUser();
            await InsertAsync(connection, transaction, table, first);
            if (updateExisting)
            {
                await InsertAsync(connection, transaction, table, second);
                await AssertSqlFailureAsync([2601, 2627], () =>
                    ExecuteAsync(connection, transaction,
                        $"UPDATE dbo.[{table}] SET [{field}]=@value WHERE Id=@id;",
                        ("@value", first[field]), ("@id", second["Id"])));
            }
            else
            {
                second[field] = first[field];
                await AssertSqlFailureAsync([2601, 2627], () =>
                    InsertAsync(connection, transaction, table, second));
            }
            await transaction.RollbackAsync();
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Concurrent_email_inserts_commit_exactly_one_account(bool viaEf)
    {
        var email = Guid.NewGuid().ToString("N").ToUpperInvariant() + "@EXAMPLE.TEST";
        var gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        async Task<SqlException?> AttemptAsync()
        {
            await using var connection = await fixture.OpenAsync(viaEf);
            var user = NewUser();
            user["NormalizedEmail"] = email;
            await gate.Task;
            try
            {
                await InsertAsync(connection, null, "AspNetUsers", user);
                return null;
            }
            catch (SqlException exception)
            {
                return exception;
            }
        }
        var first = AttemptAsync();
        var second = AttemptAsync();
        gate.SetResult(true);
        var outcomes = await Task.WhenAll(first, second);
        Assert.Single(outcomes, value => value is null);
        var failure = Assert.Single(outcomes, value => value is not null);
        Assert.Contains(failure!.Number, new[] { 2601, 2627 });
        await using var verification = await fixture.OpenAsync(viaEf);
        Assert.Equal(1, await CountAsync(verification, null,
            "SELECT COUNT(*) FROM dbo.AspNetUsers WHERE NormalizedEmail=@email;", ("@email", email)));
    }

    [Theory]
    [MemberData(nameof(InvalidUserValues))]
    public async Task Database_enforces_field_constraints_on_insert_and_update(
        bool viaEf, string field, object? value, int[] expectedErrors)
    {
        await using var connection = await fixture.OpenAsync(viaEf);
        foreach (var updateExisting in new[] { false, true })
        {
            await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync();
            var user = NewUser();
            if (updateExisting)
            {
                await InsertAsync(connection, transaction, "AspNetUsers", user);
                await AssertSqlFailureAsync(expectedErrors, () =>
                    ExecuteAsync(connection, transaction,
                        $"UPDATE dbo.AspNetUsers SET [{field}]=@value WHERE Id=@id;",
                        ("@value", value), ("@id", user["Id"])));
            }
            else
            {
                user[field] = value;
                await AssertSqlFailureAsync(expectedErrors, () =>
                    InsertAsync(connection, transaction, "AspNetUsers", user));
            }
            await transaction.RollbackAsync();
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Valid_username_boundaries_are_accepted_and_role_names_are_required(bool viaEf)
    {
        await using var connection = await fixture.OpenAsync(viaEf);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync();
        foreach (var username in new[] { "A_b", "Z" + new string('x', 29) })
        {
            var user = NewUser();
            user["UserName"] = username;
            user["NormalizedUserName"] = username.ToUpperInvariant();
            await InsertAsync(connection, transaction, "AspNetUsers", user);
        }
        foreach (var field in new[] { "Name", "NormalizedName" })
        {
            var role = NewRole();
            role[field] = null;
            await AssertSqlFailureAsync([515], () =>
                InsertAsync(connection, transaction, "AspNetRoles", role));
        }
        await transaction.RollbackAsync();
    }

    [Theory]
    [MemberData(nameof(ForeignKeyCases))]
    public async Task Every_foreign_key_rejects_an_orphan(bool viaEf, string dependency)
    {
        await using var connection = await fixture.OpenAsync(viaEf);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync();
        var user = NewUser();
        await InsertAsync(connection, transaction, "AspNetUsers", user);
        var badId = Guid.NewGuid();
        var roleParent = dependency is "RoleClaims" or "UserRoles.RoleId";
        var userId = roleParent ? (Guid)user["Id"]! : badId;
        var roleId = roleParent ? badId : UserRoleId;
        await AssertSqlFailureAsync([547], () =>
            InsertDependentAsync(connection, transaction, dependency, userId, roleId));
        await transaction.RollbackAsync();
    }

    [Theory]
    [MemberData(nameof(ForeignKeyCases))]
    public async Task Every_foreign_key_blocks_direct_parent_deletion_without_removing_children(
        bool viaEf, string dependency)
    {
        await using var connection = await fixture.OpenAsync(viaEf);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync();
        var user = NewUser();
        var role = NewRole();
        await InsertAsync(connection, transaction, "AspNetUsers", user);
        await InsertAsync(connection, transaction, "AspNetRoles", role);
        var userId = (Guid)user["Id"]!;
        var roleId = (Guid)role["Id"]!;
        await InsertDependentAsync(connection, transaction, dependency, userId, roleId);
        var roleParent = dependency is "RoleClaims" or "UserRoles.RoleId";
        var table = roleParent ? "AspNetRoles" : "AspNetUsers";
        var id = roleParent ? roleId : userId;
        await AssertSqlFailureAsync([547], () =>
            ExecuteAsync(connection, transaction, $"DELETE FROM dbo.[{table}] WHERE Id=@id;", ("@id", id)));
        Assert.Equal(1, await CountAsync(connection, transaction,
            $"SELECT COUNT(*) FROM dbo.[{table}] WHERE Id=@id;", ("@id", id)));
        var childTable = dependency.StartsWith("UserRoles", StringComparison.Ordinal)
            ? "AspNetUserRoles"
            : "AspNet" + dependency;
        var childKey = roleParent ? "RoleId" : "UserId";
        Assert.Equal(1, await CountAsync(connection, transaction,
            $"SELECT COUNT(*) FROM dbo.[{childTable}] WHERE [{childKey}]=@id;", ("@id", id)));
        await transaction.RollbackAsync();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Composite_keys_reject_duplicates_but_allow_distinct_associations(bool viaEf)
    {
        await using var connection = await fixture.OpenAsync(viaEf);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync();
        var first = NewUser();
        var second = NewUser();
        await InsertAsync(connection, transaction, "AspNetUsers", first);
        await InsertAsync(connection, transaction, "AspNetUsers", second);
        var userId = (Guid)first["Id"]!;
        var otherId = (Guid)second["Id"]!;
        await InsertDependentAsync(connection, transaction, "UserRoles.UserId", userId, UserRoleId);
        await AssertSqlFailureAsync([2601, 2627], () =>
            InsertDependentAsync(connection, transaction, "UserRoles.UserId", userId, UserRoleId));
        await InsertDependentAsync(connection, transaction, "UserRoles.UserId", userId, ModeratorRoleId);

        const string provider = "fixture-provider";
        var key = Guid.NewGuid().ToString("N");
        const string loginSql =
            "INSERT dbo.AspNetUserLogins(LoginProvider,ProviderKey,UserId) VALUES(@provider,@key,@user);";
        await ExecuteAsync(connection, transaction, loginSql,
            ("@provider", provider), ("@key", key), ("@user", userId));
        await AssertSqlFailureAsync([2601, 2627], () => ExecuteAsync(connection, transaction, loginSql,
            ("@provider", provider), ("@key", key), ("@user", otherId)));
        await ExecuteAsync(connection, transaction, loginSql,
            ("@provider", provider), ("@key", key + "different"), ("@user", otherId));

        const string tokenSql =
            "INSERT dbo.AspNetUserTokens(UserId,LoginProvider,Name,Value) VALUES(@user,@provider,@name,N'fictional');";
        await ExecuteAsync(connection, transaction, tokenSql,
            ("@user", userId), ("@provider", provider), ("@name", "fixture-token"));
        await AssertSqlFailureAsync([2601, 2627], () => ExecuteAsync(connection, transaction, tokenSql,
            ("@user", userId), ("@provider", provider), ("@name", "fixture-token")));
        await ExecuteAsync(connection, transaction, tokenSql,
            ("@user", otherId), ("@provider", provider), ("@name", "fixture-token"));
        Assert.Equal(2, await CountAsync(connection, transaction,
            "SELECT COUNT(*) FROM dbo.AspNetUserRoles WHERE UserId=@id;", ("@id", userId)));
        Assert.Equal(2, await CountAsync(connection, transaction,
            "SELECT COUNT(*) FROM dbo.AspNetUserTokens WHERE UserId IN(@first,@second);",
            ("@first", userId), ("@second", otherId)));
        await transaction.RollbackAsync();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Utc_creation_default_and_named_defaults_survive_an_ordinary_update(bool viaEf)
    {
        await using var connection = await fixture.OpenAsync(viaEf);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync();
        var before = await DateAsync(connection, transaction, "SELECT SYSUTCDATETIME();");
        var user = NewUser();
        user.Remove("LockoutEnabled");
        user.Remove("IsSuspended");
        await InsertAsync(connection, transaction, "AspNetUsers", user);
        var after = await DateAsync(connection, transaction, "SELECT SYSUTCDATETIME();");
        var created = await DateAsync(connection, transaction,
            "SELECT CreatedAtUtc FROM dbo.AspNetUsers WHERE Id=@id;", ("@id", user["Id"]));
        Assert.InRange(created, before, after);
        Assert.Equal(1, await CountAsync(connection, transaction,
            "SELECT COUNT(*) FROM dbo.AspNetUsers WHERE Id=@id AND LockoutEnabled=1 AND IsSuspended=0;",
            ("@id", user["Id"])));
        await ExecuteAsync(connection, transaction,
            "UPDATE dbo.AspNetUsers SET DisplayName=N'Updated display' WHERE Id=@id;", ("@id", user["Id"]));
        Assert.Equal(created, await DateAsync(connection, transaction,
            "SELECT CreatedAtUtc FROM dbo.AspNetUsers WHERE Id=@id;", ("@id", user["Id"])));
        Assert.Equal(3, await CountAsync(connection, transaction,
            "SELECT COUNT(*) FROM sys.default_constraints d JOIN sys.columns c " +
            "ON c.object_id=d.parent_object_id AND c.column_id=d.parent_column_id " +
            "WHERE d.parent_object_id=OBJECT_ID(N'dbo.AspNetUsers') AND d.is_system_named=0 " +
            "AND c.name IN(N'CreatedAtUtc',N'LockoutEnabled',N'IsSuspended');"));
        await transaction.RollbackAsync();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Rolling_back_an_account_and_membership_leaves_neither_record(bool viaEf)
    {
        await using var connection = await fixture.OpenAsync(viaEf);
        var user = NewUser();
        var id = (Guid)user["Id"]!;
        await using (var transaction = (SqlTransaction)await connection.BeginTransactionAsync())
        {
            await InsertAsync(connection, transaction, "AspNetUsers", user);
            await InsertDependentAsync(connection, transaction, "UserRoles.UserId", id, UserRoleId);
            Assert.Equal(1, await CountAsync(connection, transaction,
                "SELECT COUNT(*) FROM dbo.AspNetUserRoles WHERE UserId=@id;", ("@id", id)));
            await transaction.RollbackAsync();
        }
        Assert.Equal(0, await CountAsync(connection, null,
            "SELECT COUNT(*) FROM dbo.AspNetUsers WHERE Id=@id;", ("@id", id)));
        Assert.Equal(0, await CountAsync(connection, null,
            "SELECT COUNT(*) FROM dbo.AspNetUserRoles WHERE UserId=@id;", ("@id", id)));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Actual_identity_user_store_rejects_a_stale_update(bool viaEf)
    {
        var user = NewUser();
        await using (var connection = await fixture.OpenAsync(viaEf))
        {
            await InsertAsync(connection, null, "AspNetUsers", user);
        }
        var id = (Guid)user["Id"]!;
        await using var firstContext = fixture.CreateContext(viaEf);
        await using var secondContext = fixture.CreateContext(viaEf);
        var first = await firstContext.Users.SingleAsync(account => account.Id == id);
        var second = await secondContext.Users.SingleAsync(account => account.Id == id);
        using var firstStore = new UserStore<ApplicationUser, IdentityRole<Guid>,
            SocialWorld.Infrastructure.Persistence.SocialWorldDbContext, Guid>(firstContext);
        using var secondStore = new UserStore<ApplicationUser, IdentityRole<Guid>,
            SocialWorld.Infrastructure.Persistence.SocialWorldDbContext, Guid>(secondContext);
        first.DisplayName = "First writer";
        second.DisplayName = "Stale writer";
        Assert.True((await firstStore.UpdateAsync(first)).Succeeded);
        var stale = await secondStore.UpdateAsync(second);
        Assert.False(stale.Succeeded);
        Assert.Contains(stale.Errors, error => error.Code == "ConcurrencyFailure");
        await using var verification = fixture.CreateContext(viaEf);
        Assert.Equal("First writer", (await verification.Users.SingleAsync(account => account.Id == id)).DisplayName);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Actual_identity_role_store_rejects_a_stale_update(bool viaEf)
    {
        var role = NewRole();
        await using (var connection = await fixture.OpenAsync(viaEf))
        {
            await InsertAsync(connection, null, "AspNetRoles", role);
        }
        var id = (Guid)role["Id"]!;
        await using var firstContext = fixture.CreateContext(viaEf);
        await using var secondContext = fixture.CreateContext(viaEf);
        var first = await firstContext.Roles.SingleAsync(value => value.Id == id);
        var second = await secondContext.Roles.SingleAsync(value => value.Id == id);
        using var firstStore = new RoleStore<IdentityRole<Guid>,
            SocialWorld.Infrastructure.Persistence.SocialWorldDbContext, Guid>(firstContext);
        using var secondStore = new RoleStore<IdentityRole<Guid>,
            SocialWorld.Infrastructure.Persistence.SocialWorldDbContext, Guid>(secondContext);
        first.Name = "First_" + Guid.NewGuid().ToString("N");
        first.NormalizedName = first.Name.ToUpperInvariant();
        second.Name = "Stale_" + Guid.NewGuid().ToString("N");
        second.NormalizedName = second.Name.ToUpperInvariant();
        Assert.True((await firstStore.UpdateAsync(first)).Succeeded);
        var stale = await secondStore.UpdateAsync(second);
        Assert.False(stale.Succeeded);
        Assert.Contains(stale.Errors, error => error.Code == "ConcurrencyFailure");
        await using var verification = fixture.CreateContext(viaEf);
        Assert.Equal(first.Name, (await verification.Roles.SingleAsync(value => value.Id == id)).Name);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Both_install_paths_and_role_seed_are_repeatable_without_changing_existing_data(bool viaEf)
    {
        var sentinel = NewUser();
        var customRole = NewRole();
        string[] rolesBefore;
        string[] historyBefore;
        await using (var connection = await fixture.OpenAsync(viaEf))
        {
            await InsertAsync(connection, null, "AspNetUsers", sentinel);
            await InsertAsync(connection, null, "AspNetRoles", customRole);
            await InsertDependentAsync(connection, null, "UserRoles.UserId", (Guid)sentinel["Id"]!, UserRoleId);
            rolesBefore = await ReadStringsAsync(connection, null,
                "SELECT CONVERT(nvarchar(36),Id)+N'|'+Name+N'|'+NormalizedName+N'|'+COALESCE(ConcurrencyStamp,N'') " +
                "FROM dbo.AspNetRoles ORDER BY Id;");
            historyBefore = await ReadStringsAsync(connection, null,
                "SELECT MigrationId+N'|'+ProductVersion FROM dbo.__EFMigrationsHistory ORDER BY MigrationId;");
        }
        Assert.NotEmpty(historyBefore);
        await using (var context = fixture.CreateContext(viaEf))
        {
            await context.Database.MigrateAsync();
        }
        await fixture.RunScriptAsync(viaEf, "02-full-schema.sql");
        await fixture.RunScriptAsync(viaEf, "03-seed-roles.sql");
        await fixture.RunScriptAsync(viaEf, "03-seed-roles.sql");
        await using var verification = await fixture.OpenAsync(viaEf);
        Assert.Equal(rolesBefore, await ReadStringsAsync(verification, null,
            "SELECT CONVERT(nvarchar(36),Id)+N'|'+Name+N'|'+NormalizedName+N'|'+COALESCE(ConcurrencyStamp,N'') " +
            "FROM dbo.AspNetRoles ORDER BY Id;"));
        Assert.Equal(historyBefore, await ReadStringsAsync(verification, null,
            "SELECT MigrationId+N'|'+ProductVersion FROM dbo.__EFMigrationsHistory ORDER BY MigrationId;"));
        Assert.Equal(1, await CountAsync(verification, null,
            "SELECT COUNT(*) FROM dbo.AspNetUsers WHERE Id=@id AND DisplayName=@name AND Email=@email;",
            ("@id", sentinel["Id"]), ("@name", sentinel["DisplayName"]), ("@email", sentinel["Email"])));
        Assert.Equal(1, await CountAsync(verification, null,
            "SELECT COUNT(*) FROM dbo.AspNetUserRoles WHERE UserId=@id AND RoleId=@role;",
            ("@id", sentinel["Id"]), ("@role", UserRoleId)));
        foreach (var expected in new[]
                 { (UserRoleId, "User", "USER"), (ModeratorRoleId, "Moderator", "MODERATOR"), (AdminRoleId, "Admin", "ADMIN") })
        {
            Assert.Equal(1, await CountAsync(verification, null,
                "SELECT COUNT(*) FROM dbo.AspNetRoles WHERE Id=@id AND Name=@name AND NormalizedName=@normalized;",
                ("@id", expected.Item1), ("@name", expected.Item2), ("@normalized", expected.Item3)));
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Installed_migration_history_is_current_and_model_has_no_unrecorded_changes(bool viaEf)
    {
        await using var context = fixture.CreateContext(viaEf);
        Assert.False(context.Database.HasPendingModelChanges());
        var declared = context.Database.GetMigrations().ToArray();
        Assert.NotEmpty(declared);
        Assert.Equal(declared, (await context.Database.GetAppliedMigrationsAsync()).ToArray());
        Assert.Empty(await context.Database.GetPendingMigrationsAsync());
    }

    private static Dictionary<string, object?> NewUser()
    {
        var suffix = Guid.NewGuid().ToString("N");
        var username = "u" + suffix[..20];
        var email = suffix + "@example.test";
        return new()
        {
            ["Id"] = Guid.NewGuid(),
            ["UserName"] = username,
            ["NormalizedUserName"] = username.ToUpperInvariant(),
            ["Email"] = email,
            ["NormalizedEmail"] = email.ToUpperInvariant(),
            ["EmailConfirmed"] = false,
            ["ConcurrencyStamp"] = Guid.NewGuid().ToString("N"),
            ["SecurityStamp"] = Guid.NewGuid().ToString("N"),
            ["PhoneNumberConfirmed"] = false,
            ["TwoFactorEnabled"] = false,
            ["LockoutEnabled"] = true,
            ["AccessFailedCount"] = 0,
            ["DisplayName"] = "Fictional integration account",
            ["IsSuspended"] = false
        };
    }

    private static Dictionary<string, object?> NewRole()
    {
        var name = "Fixture_" + Guid.NewGuid().ToString("N");
        return new()
        {
            ["Id"] = Guid.NewGuid(), ["Name"] = name,
            ["NormalizedName"] = name.ToUpperInvariant(), ["ConcurrencyStamp"] = Guid.NewGuid().ToString("N")
        };
    }

    private static async Task InsertAsync(SqlConnection connection, SqlTransaction? transaction,
        string table, Dictionary<string, object?> values)
    {
        var names = values.Keys.ToArray();
        var columns = string.Join(",", names.Select(name => "[" + name + "]"));
        var parameters = string.Join(",", names.Select((_, index) => "@p" + index));
        var arguments = names.Select((name, index) => ("@p" + index, values[name])).ToArray();
        await ExecuteAsync(connection, transaction,
            $"INSERT dbo.[{table}]({columns}) VALUES({parameters});", arguments);
    }

    private static Task InsertDependentAsync(SqlConnection connection, SqlTransaction? transaction,
        string dependency, Guid user, Guid role)
    {
        var sql = dependency switch
        {
            "UserClaims" => "INSERT dbo.AspNetUserClaims(UserId,ClaimType,ClaimValue) VALUES(@user,N'fixture',N'value');",
            "UserLogins" => "INSERT dbo.AspNetUserLogins(LoginProvider,ProviderKey,UserId) VALUES(N'fixture',@key,@user);",
            "UserTokens" => "INSERT dbo.AspNetUserTokens(UserId,LoginProvider,Name,Value) VALUES(@user,N'fixture',N'token',N'fictional');",
            "UserRoles.UserId" or "UserRoles.RoleId" => "INSERT dbo.AspNetUserRoles(UserId,RoleId) VALUES(@user,@role);",
            "RoleClaims" => "INSERT dbo.AspNetRoleClaims(RoleId,ClaimType,ClaimValue) VALUES(@role,N'fixture',N'value');",
            _ => throw new ArgumentOutOfRangeException(nameof(dependency))
        };
        return ExecuteAsync(connection, transaction, sql,
            ("@user", user), ("@role", role), ("@key", Guid.NewGuid().ToString("N")));
    }

    private static SqlCommand Command(SqlConnection connection, SqlTransaction? transaction,
        string sql, params (string Name, object? Value)[] values)
    {
        var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        command.CommandTimeout = 60;
        foreach (var (name, value) in values)
        {
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        }
        return command;
    }

    private static async Task ExecuteAsync(SqlConnection connection, SqlTransaction? transaction,
        string sql, params (string Name, object? Value)[] values)
    {
        await using var command = Command(connection, transaction, sql, values);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<int> CountAsync(SqlConnection connection, SqlTransaction? transaction,
        string sql, params (string Name, object? Value)[] values)
    {
        await using var command = Command(connection, transaction, sql, values);
        return Convert.ToInt32(await command.ExecuteScalarAsync());
    }

    private static async Task<DateTime> DateAsync(SqlConnection connection, SqlTransaction? transaction,
        string sql, params (string Name, object? Value)[] values)
    {
        await using var command = Command(connection, transaction, sql, values);
        return Convert.ToDateTime(await command.ExecuteScalarAsync());
    }

    private static async Task<string[]> ReadStringsAsync(
        SqlConnection connection, SqlTransaction? transaction, string sql)
    {
        await using var command = Command(connection, transaction, sql);
        await using var reader = await command.ExecuteReaderAsync();
        var values = new List<string>();
        while (await reader.ReadAsync())
        {
            values.Add(reader.GetString(0));
        }
        return values.ToArray();
    }

    private static async Task AssertSqlFailureAsync(int[] expectedNumbers, Func<Task> operation)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(operation);
        Assert.True(exception.Errors.Cast<SqlError>().Any(error => expectedNumbers.Contains(error.Number)),
            $"Expected SQL error {string.Join("/", expectedNumbers)}; got {string.Join(",", exception.Errors.Cast<SqlError>().Select(error => error.Number))}.");
    }
}

