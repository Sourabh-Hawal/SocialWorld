using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SocialWorld.Infrastructure.Identity;
using SocialWorld.Infrastructure.Persistence;
using Xunit;

namespace SocialWorld.IntegrationTests;

[Collection(SqlServerCollection.Name)]
public sealed class ProfileApiTests(SqlServerFixture fixture)
{
    private static readonly byte[] OnePixelPng = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==");

    [Fact]
    public async Task Public_profile_hides_secrets_and_suspended_accounts()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        var (userId, username, email, token) = await RegisterAndSignInAsync(factory, client, "read");

        using var response = await client.GetAsync("/api/profiles/" + username);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var raw = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain(email, raw, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("passwordHash", raw, StringComparison.OrdinalIgnoreCase);
        using var body = JsonDocument.Parse(raw);
        var profile = body.RootElement;
        Assert.Equal(userId, profile.GetProperty("userId").GetGuid());
        Assert.Equal(username, profile.GetProperty("username").GetString());
        Assert.Equal(0, profile.GetProperty("postCount").GetInt32());
        Assert.Equal(0, profile.GetProperty("followerCount").GetInt32());
        Assert.Equal(0, profile.GetProperty("followingCount").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(profile.GetProperty("version").GetString()));
        Assert.False(profile.TryGetProperty("email", out _));

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SocialWorldDbContext>();
            var stored = await db.Users.Where(user => user.Id == userId).Select(user => user.CreatedAtUtc).SingleAsync();
            Assert.Equal(stored, profile.GetProperty("joinedAtUtc").GetDateTime().ToUniversalTime());
            Assert.Equal(1, await db.UserProfiles.CountAsync(item => item.UserId == userId));
        }

        using var missing = await client.GetAsync("/api/profiles/missing_person");
        await AssertProblemAsync(missing, 404);

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await users.FindByIdAsync(userId.ToString());
            user!.IsSuspended = true;
            Assert.True((await users.UpdateAsync(user)).Succeeded);
        }

        using var hidden = await client.GetAsync("/api/profiles/" + username);
        await AssertProblemAsync(hidden, 404);
        Assert.DoesNotContain(email, await hidden.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
        _ = token;
    }

    [Fact]
    public async Task Owner_update_requires_a_current_version_and_keeps_the_username()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        var (userId, username, _, token) = await RegisterAndSignInAsync(factory, client, "edit");
        var version = await VersionAsync(client, username);

        using var missingVersion = Authorized(HttpMethod.Patch, "/api/profiles/me", token);
        missingVersion.Content = JsonContent.Create(new { displayName = "Edited Name", bio = "Hello" });
        using var missingResponse = await client.SendAsync(missingVersion);
        await AssertProblemAsync(missingResponse, 428);

        using var invalid = Authorized(HttpMethod.Patch, "/api/profiles/me", token);
        invalid.Headers.TryAddWithoutValidation("If-Match", version);
        invalid.Content = JsonContent.Create(new
        {
            displayName = "A",
            bio = new string('b', 501),
            website = "http://example.com",
            location = new string('l', 101),
            username = "hacked"
        });
        using var invalidResponse = await client.SendAsync(invalid);
        await AssertProblemAsync(invalidResponse, 400);

        using var credentials = Authorized(HttpMethod.Patch, "/api/profiles/me", token);
        credentials.Headers.TryAddWithoutValidation("If-Match", version);
        credentials.Content = JsonContent.Create(new
        {
            displayName = "Edited Name",
            website = "https://user:secret@example.com/path"
        });
        using var credentialsResponse = await client.SendAsync(credentials);
        await AssertProblemAsync(credentialsResponse, 400);

        using var update = Authorized(HttpMethod.Patch, "/api/profiles/me", token);
        update.Headers.TryAddWithoutValidation("If-Match", version);
        update.Content = JsonContent.Create(new
        {
            displayName = "Edited Name",
            bio = "Hello from Pune",
            website = "https://example.com/notes",
            location = "Pune",
            username = "hacked"
        });
        using var updated = await client.SendAsync(update);
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        var updatedBody = await updated.Content.ReadFromJsonAsync<JsonElement>();
        var nextVersion = updatedBody.GetProperty("version").GetString();
        Assert.Equal(username, updatedBody.GetProperty("username").GetString());
        Assert.Equal("Edited Name", updatedBody.GetProperty("displayName").GetString());
        Assert.Equal("Hello from Pune", updatedBody.GetProperty("bio").GetString());
        Assert.Equal("https://example.com/notes", updatedBody.GetProperty("website").GetString());
        Assert.Equal("Pune", updatedBody.GetProperty("location").GetString());
        Assert.NotEqual(version, nextVersion);

        using var stale = Authorized(HttpMethod.Patch, "/api/profiles/me", token);
        stale.Headers.TryAddWithoutValidation("If-Match", version);
        stale.Content = JsonContent.Create(new { displayName = "Edited Name", bio = "Too late" });
        using var staleResponse = await client.SendAsync(stale);
        await AssertProblemAsync(staleResponse, 412);

        using var clear = Authorized(HttpMethod.Patch, "/api/profiles/me", token);
        clear.Headers.TryAddWithoutValidation("If-Match", nextVersion);
        clear.Content = JsonContent.Create(new { displayName = "Edited Name", website = "  " });
        using var cleared = await client.SendAsync(clear);
        Assert.Equal(HttpStatusCode.OK, cleared.StatusCode);
        var clearedBody = await cleared.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(JsonValueKind.Null, clearedBody.GetProperty("website").ValueKind);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SocialWorldDbContext>();
        var stored = await db.Users.SingleAsync(user => user.Id == userId);
        Assert.Equal(username, stored.UserName);
        Assert.Equal("Edited Name", stored.DisplayName);
    }

    [Fact]
    public async Task Avatar_upload_is_private_replaceable_and_removed_with_the_file()
    {
        await using var factory = Factory();
        using var ownerClient = factory.CreateHttpsClient();
        using var visitorClient = factory.CreateHttpsClient();
        var (_, username, _, ownerToken) = await RegisterAndSignInAsync(factory, ownerClient, "pic");
        var (_, _, _, visitorToken) = await RegisterAndSignInAsync(factory, visitorClient, "view");

        using var anonymous = new HttpRequestMessage(HttpMethod.Post, "/api/profiles/me/avatar")
        {
            Content = ImageContent(OnePixelPng, "avatar.png")
        };
        using var anonymousResponse = await ownerClient.SendAsync(anonymous);
        await AssertProblemAsync(anonymousResponse, 401);

        using var svg = Authorized(HttpMethod.Post, "/api/profiles/me/avatar", ownerToken);
        svg.Content = ImageContent("<svg xmlns=\"http://www.w3.org/2000/svg\"></svg>"u8.ToArray(), "avatar.svg");
        using var svgResponse = await ownerClient.SendAsync(svg);
        await AssertProblemAsync(svgResponse, 415);

        using var upload = Authorized(HttpMethod.Post, "/api/profiles/me/avatar", ownerToken);
        upload.Content = ImageContent(OnePixelPng, "..\\secret.png");
        using var uploaded = await ownerClient.SendAsync(upload);
        Assert.Equal(HttpStatusCode.OK, uploaded.StatusCode);
        var uploadedRaw = await uploaded.Content.ReadAsStringAsync();
        Assert.DoesNotContain("secret", uploadedRaw, StringComparison.OrdinalIgnoreCase);
        using var uploadedDocument = JsonDocument.Parse(uploadedRaw);
        var firstUrl = uploadedDocument.RootElement.GetProperty("avatarUrl").GetString();
        Assert.NotNull(firstUrl);
        Assert.StartsWith("/api/media/", firstUrl, StringComparison.Ordinal);

        using var ownerRead = Authorized(HttpMethod.Get, firstUrl!, ownerToken);
        using var ownerBytes = await ownerClient.SendAsync(ownerRead);
        Assert.Equal(HttpStatusCode.OK, ownerBytes.StatusCode);
        Assert.Equal("image/png", ownerBytes.Content.Headers.ContentType!.MediaType);
        Assert.Equal(OnePixelPng, await ownerBytes.Content.ReadAsByteArrayAsync());
        Assert.Contains("no-store", ownerBytes.Headers.CacheControl!.ToString(), StringComparison.OrdinalIgnoreCase);

        using var publicRead = new HttpRequestMessage(HttpMethod.Get, firstUrl);
        using var publicBytes = await visitorClient.SendAsync(publicRead);
        await AssertProblemAsync(publicBytes, 401);

        using var visitorRead = Authorized(HttpMethod.Get, firstUrl!, visitorToken);
        using var visitorBytes = await visitorClient.SendAsync(visitorRead);
        Assert.Equal(HttpStatusCode.OK, visitorBytes.StatusCode);

        using var replacement = Authorized(HttpMethod.Post, "/api/profiles/me/avatar", ownerToken);
        replacement.Content = ImageContent(OnePixelPng, "next.png");
        using var replaced = await ownerClient.SendAsync(replacement);
        Assert.Equal(HttpStatusCode.OK, replaced.StatusCode);
        var secondUrl = (await replaced.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("avatarUrl").GetString();
        Assert.NotEqual(firstUrl, secondUrl);

        using var stale = Authorized(HttpMethod.Get, firstUrl!, ownerToken);
        using var staleBytes = await ownerClient.SendAsync(stale);
        await AssertProblemAsync(staleBytes, 404);

        using var remove = Authorized(HttpMethod.Delete, "/api/profiles/me/avatar", ownerToken);
        using var removed = await ownerClient.SendAsync(remove);
        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
        var after = await ProfileAsync(ownerClient, username, ownerToken);
        Assert.Equal(JsonValueKind.Null, after.GetProperty("avatarUrl").ValueKind);
        using var gone = Authorized(HttpMethod.Get, secondUrl!, ownerToken);
        using var goneBytes = await ownerClient.SendAsync(gone);
        await AssertProblemAsync(goneBytes, 404);
    }

    [Fact]
    public async Task Avatar_over_the_configured_limit_is_rejected()
    {
        await using var factory = Factory(new Dictionary<string, string?> { ["Media:MaxAvatarBytes"] = "32" });
        using var client = factory.CreateHttpsClient();
        var (_, _, _, token) = await RegisterAndSignInAsync(factory, client, "big");
        using var upload = Authorized(HttpMethod.Post, "/api/profiles/me/avatar", token);
        upload.Content = ImageContent(OnePixelPng, "avatar.png");
        using var response = await client.SendAsync(upload);
        await AssertProblemAsync(response, 413);
    }

    [Fact]
    public async Task Legacy_profile_row_is_created_for_the_owner_only()
    {
        await using var factory = Factory();
        using var client = factory.CreateHttpsClient();
        var (userId, username, _, token) = await RegisterAndSignInAsync(factory, client, "legacy");
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SocialWorldDbContext>();
            var profile = await db.UserProfiles.SingleAsync(item => item.UserId == userId);
            db.UserProfiles.Remove(profile);
            await db.SaveChangesAsync();
        }

        using var anonymous = await client.GetAsync("/api/profiles/" + username);
        Assert.Equal(HttpStatusCode.OK, anonymous.StatusCode);
        var anonymousBody = await anonymous.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(JsonValueKind.Null, anonymousBody.GetProperty("version").ValueKind);
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SocialWorldDbContext>();
            Assert.Equal(0, await db.UserProfiles.CountAsync(item => item.UserId == userId));
        }

        var restored = await ProfileAsync(client, username, token);
        Assert.False(string.IsNullOrWhiteSpace(restored.GetProperty("version").GetString()));
    }

    private ApiTestFactory Factory(IReadOnlyDictionary<string, string?>? overrides = null) =>
        new(fixture.Database(true).ConnectionString, overrides: overrides);

    private static async Task<(Guid UserId, string Username, string Email, string Token)> RegisterAndSignInAsync(
        ApiTestFactory factory, HttpClient client, string prefix)
    {
        var suffix = Guid.NewGuid().ToString("N");
        var username = prefix + "_" + suffix[..12];
        var email = username + "@example.test";
        const string password = "S0cialWorld!123";
        using var registration = await client.PostAsJsonAsync("/api/auth/register", new
        {
            displayName = "Profile User",
            username,
            email,
            password,
            confirmPassword = password
        });
        Assert.Equal(HttpStatusCode.Created, registration.StatusCode);
        var registrationBody = await registration.Content.ReadFromJsonAsync<JsonElement>();
        var userId = registrationBody.GetProperty("id").GetGuid();
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await users.FindByIdAsync(userId.ToString());
            user!.EmailConfirmed = true;
            Assert.True((await users.UpdateAsync(user)).Succeeded);
        }

        using var login = await client.PostAsJsonAsync("/api/auth/login", new { email, password });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var token = (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString();
        return (userId, username, email, token!);
    }

    private static async Task<string> VersionAsync(HttpClient client, string username)
    {
        using var response = await client.GetAsync("/api/profiles/" + username);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("version").GetString()!;
    }

    private static async Task<JsonElement> ProfileAsync(HttpClient client, string username, string token)
    {
        using var request = Authorized(HttpMethod.Get, "/api/profiles/" + username, token);
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>())!.Clone();
    }

    private static HttpRequestMessage Authorized(HttpMethod method, string path, string token)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return request;
    }

    private static MultipartFormDataContent ImageContent(byte[] bytes, string fileName)
    {
        var content = new MultipartFormDataContent();
        var image = new ByteArrayContent(bytes);
        image.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        content.Add(image, "file", fileName);
        return content;
    }

    private static async Task AssertProblemAsync(HttpResponseMessage response, int status)
    {
        Assert.Equal(status, (int)response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(status, body.GetProperty("status").GetInt32());
    }
}
