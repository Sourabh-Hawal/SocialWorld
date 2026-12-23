using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SocialWorld.Infrastructure.Persistence.Moderation;
using Xunit;

namespace SocialWorld.IntegrationTests;

[Collection(SqlServerCollection.Name)]
public sealed class ModerationApiTests(SqlServerFixture fixture)
{
    [Fact]
    public async Task Visible_user_report_is_private_to_moderators_and_action_is_concurrency_checked()
    {
        await using var factory = new ApiTestFactory(fixture.Database(true).ConnectionString);
        using var client = factory.CreateHttpsClient();
        await using var db = fixture.CreateContext(true);
        var reporter = EngagementApiTests.User(); var target = EngagementApiTests.User();
        db.Users.AddRange(reporter, target); await db.SaveChangesAsync();

        using var request = ApiTestFactory.AuthorizedRequest(HttpMethod.Post, "/api/reports", ApiTestFactory.Token(subject: reporter.Id.ToString()));
        request.Content = JsonContent.Create(new { targetType = ReportTargetType.User, targetId = target.Id, reason = "Spam", description = "Repeated unsolicited messages" });
        using var createdResponse = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Created, createdResponse.StatusCode);
        var created = await createdResponse.Content.ReadFromJsonAsync<JsonElement>();
        var reportId = created.GetProperty("id").GetGuid();

        using (var duplicate = ApiTestFactory.AuthorizedRequest(HttpMethod.Post, "/api/reports", ApiTestFactory.Token(subject: reporter.Id.ToString())))
        {
            duplicate.Content = JsonContent.Create(new { targetType = ReportTargetType.User, targetId = target.Id, reason = "Spam" });
            Assert.Equal(HttpStatusCode.Conflict, (await client.SendAsync(duplicate)).StatusCode);
        }
        using (var forbidden = ApiTestFactory.AuthorizedRequest(HttpMethod.Get, "/api/moderation/reports", ApiTestFactory.Token(subject: reporter.Id.ToString())))
            Assert.Equal(HttpStatusCode.Forbidden, (await client.SendAsync(forbidden)).StatusCode);

        using var list = ApiTestFactory.AuthorizedRequest(HttpMethod.Get, "/api/moderation/reports", ApiTestFactory.Token(role: "Moderator", subject: target.Id.ToString()));
        using var listResponse = await client.SendAsync(list);
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var page = await listResponse.Content.ReadFromJsonAsync<JsonElement>();
        var row = Assert.Single(page.GetProperty("items").EnumerateArray());
        var version = row.GetProperty("version").GetString()!;

        using var action = ApiTestFactory.AuthorizedRequest(HttpMethod.Post, $"/api/moderation/reports/{reportId:D}/actions", ApiTestFactory.Token(role: "Moderator", subject: target.Id.ToString()));
        action.Headers.TryAddWithoutValidation("If-Match", $"\"{version}\"");
        action.Content = JsonContent.Create(new { actionType = ModerationActionType.Dismiss, note = "Reviewed" });
        using var actionResponse = await client.SendAsync(action);
        Assert.Equal(HttpStatusCode.OK, actionResponse.StatusCode);
        await using var verify = fixture.CreateContext(true);
        Assert.Equal(ReportStatus.Dismissed, await verify.Reports.Where(item => item.Id == reportId).Select(item => item.Status).SingleAsync());
        Assert.Equal(1, await verify.ModerationActions.CountAsync(item => item.ReportId == reportId));
        Assert.Equal(1, await verify.AuditLogs.CountAsync(item => item.TargetId == reportId));
    }
}
