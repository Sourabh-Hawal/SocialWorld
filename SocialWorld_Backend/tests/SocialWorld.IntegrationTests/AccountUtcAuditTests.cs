using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SocialWorld.Infrastructure.Identity;
using Xunit;

namespace SocialWorld.IntegrationTests;

[Collection(SqlServerCollection.Name)]
public sealed class AccountUtcAuditTests(SqlServerFixture fixture)
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Explicit_utc_creation_timestamp_round_trips_as_utc(bool viaEf)
    {
        var timestamp = new DateTime(2026, 10, 16, 8, 30, 0, DateTimeKind.Utc).AddTicks(1234567);
        var account = NewAccount(timestamp);
        await using var context = fixture.CreateContext(viaEf);
        context.Users.Add(account);
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();
        var saved = await context.Users.SingleAsync(value => value.Id == account.Id);
        Assert.Equal(timestamp, saved.CreatedAtUtc);
        Assert.Equal(DateTimeKind.Utc, saved.CreatedAtUtc.Kind);
    }

    [Theory]
    [InlineData(true, DateTimeKind.Local)]
    [InlineData(true, DateTimeKind.Unspecified)]
    [InlineData(false, DateTimeKind.Local)]
    [InlineData(false, DateTimeKind.Unspecified)]
    public async Task Explicit_non_utc_creation_timestamp_is_rejected_without_inserting_a_row(
        bool viaEf, DateTimeKind kind)
    {
        var account = NewAccount(new DateTime(2026, 10, 16, 8, 30, 0, kind));
        await using (var context = fixture.CreateContext(viaEf))
        {
            context.Users.Add(account);
            var failure = await Record.ExceptionAsync(async () => { await context.SaveChangesAsync(); });
            Assert.NotNull(failure);
            Assert.True(ContainsInvalidOperation(failure),
                "A non-UTC timestamp must be rejected by the UTC persistence guard.");
        }
        await using var connection = await fixture.OpenAsync(viaEf);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM dbo.AspNetUsers WHERE Id=@id;";
        command.Parameters.Add(new SqlParameter("@id", account.Id));
        Assert.Equal(0, Convert.ToInt32(await command.ExecuteScalarAsync()));
    }

    private static bool ContainsInvalidOperation(Exception? exception)
    {
        while (exception is not null)
        {
            if (exception is InvalidOperationException)
            {
                return true;
            }
            exception = exception.InnerException;
        }
        return false;
    }

    private static ApplicationUser NewAccount(DateTime createdAtUtc)
    {
        var suffix = Guid.NewGuid().ToString("N");
        var username = "u" + suffix[..20];
        var email = suffix + "@example.test";
        return new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = username,
            NormalizedUserName = username.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            DisplayName = "Fictional UTC test account",
            CreatedAtUtc = createdAtUtc,
            ConcurrencyStamp = Guid.NewGuid().ToString("N"),
            SecurityStamp = Guid.NewGuid().ToString("N"),
            LockoutEnabled = true
        };
    }
}

