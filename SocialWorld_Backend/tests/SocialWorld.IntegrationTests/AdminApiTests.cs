using System.Net;
using System.Security.Cryptography;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SocialWorld.Domain.Accounts;
using SocialWorld.Infrastructure.Persistence;
using SocialWorld.Infrastructure.Persistence.Authentication;
using Xunit;

namespace SocialWorld.IntegrationTests;

[Collection(SqlServerCollection.Name)]
public sealed class AdminApiTests(SqlServerFixture fixture)
{
    [Fact]
    public async Task Admin_can_list_statistics_and_suspend_reactivate_user_with_audit()
    {
        await using var factory = new ApiTestFactory(fixture.Database(true).ConnectionString);
        using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true);
        var admin = EngagementApiTests.User();
        var target = EngagementApiTests.User();
        db.Users.AddRange(admin, target);
        var now = DateTime.UtcNow;
        var session = new AuthSession { Id = Guid.NewGuid(), UserId = target.Id, CreatedAtUtc = now, AbsoluteExpiresAtUtc = now.AddDays(7) };
        db.AuthSessions.Add(session);
        db.RefreshTokens.Add(new RefreshToken { Id = Guid.NewGuid(), SessionId = session.Id, FamilyId = Guid.NewGuid(),
            TokenHash = SHA256.HashData(Guid.NewGuid().ToByteArray()), CreatedAtUtc = now, ExpiresAtUtc = now.AddDays(1) });
        var adminRole = await db.Roles.SingleAsync(role => role.Name == SystemRoles.Admin);
        var userRole = await db.Roles.SingleAsync(role => role.Name == SystemRoles.User);
        db.UserRoles.AddRange(new IdentityUserRole<Guid> { UserId = admin.Id, RoleId = adminRole.Id },
            new IdentityUserRole<Guid> { UserId = target.Id, RoleId = userRole.Id });
        await db.SaveChangesAsync();

        using (var stats = ApiTestFactory.AuthorizedRequest(HttpMethod.Get, "/api/admin/statistics", ApiTestFactory.Token(SystemRoles.Admin, admin.Id.ToString())))
        {
            using var response = await client.SendAsync(stats);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.True(body.GetProperty("totalUsers").GetInt32() >= 2);
        }

        using (var suspend = ApiTestFactory.AuthorizedRequest(HttpMethod.Put, $"/api/admin/users/{target.Id:D}/suspension", ApiTestFactory.Token(SystemRoles.Admin, admin.Id.ToString())))
        {
            suspend.Content = JsonContent.Create(new { reason = "Repeated abuse" });
            Assert.Equal(HttpStatusCode.NoContent, (await client.SendAsync(suspend)).StatusCode);
        }
        await using (var verify = fixture.CreateContext(true))
        {
            Assert.True(await verify.Users.Where(user => user.Id == target.Id).Select(user => user.IsSuspended).SingleAsync());
            Assert.NotNull(await verify.AuthSessions.Where(value => value.Id == session.Id).Select(value => value.RevokedAtUtc).SingleAsync());
            Assert.NotNull(await verify.RefreshTokens.Where(value => value.SessionId == session.Id).Select(value => value.RevokedAtUtc).SingleAsync());
            Assert.True(await verify.AuditLogs.AnyAsync(log => log.TargetId == target.Id && log.EventType == "AdminUserSuspended"));
        }

        using (var reactivate = ApiTestFactory.AuthorizedRequest(HttpMethod.Delete, $"/api/admin/users/{target.Id:D}/suspension", ApiTestFactory.Token(SystemRoles.Admin, admin.Id.ToString())))
            Assert.Equal(HttpStatusCode.NoContent, (await client.SendAsync(reactivate)).StatusCode);
        await using var final = fixture.CreateContext(true);
        Assert.False(await final.Users.Where(user => user.Id == target.Id).Select(user => user.IsSuspended).SingleAsync());
        Assert.True(await final.AuditLogs.AnyAsync(log => log.TargetId == target.Id && log.EventType == "AdminUserReactivated"));
    }

    [Fact]
    public async Task Non_admin_cannot_read_admin_routes_and_last_admin_cannot_be_suspended()
    {
        await using var factory = new ApiTestFactory(fixture.Database(true).ConnectionString);
        using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true);
        var admin = EngagementApiTests.User();
        db.Users.Add(admin);
        var role = await db.Roles.SingleAsync(value => value.Name == SystemRoles.Admin);
        db.UserRoles.Add(new IdentityUserRole<Guid> { UserId = admin.Id, RoleId = role.Id });
        await db.SaveChangesAsync();

        using (var forbidden = ApiTestFactory.AuthorizedRequest(HttpMethod.Get, "/api/admin/statistics", ApiTestFactory.Token(SystemRoles.User, admin.Id.ToString())))
            Assert.Equal(HttpStatusCode.Forbidden, (await client.SendAsync(forbidden)).StatusCode);
        using var suspend = ApiTestFactory.AuthorizedRequest(HttpMethod.Put, $"/api/admin/users/{admin.Id:D}/suspension", ApiTestFactory.Token(SystemRoles.Admin, admin.Id.ToString()));
        suspend.Content = JsonContent.Create(new { reason = "Should fail" });
        Assert.Equal(HttpStatusCode.Conflict, (await client.SendAsync(suspend)).StatusCode);
    }
}
