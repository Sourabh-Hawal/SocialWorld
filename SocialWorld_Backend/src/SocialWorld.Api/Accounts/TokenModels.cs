namespace SocialWorld.Api.Accounts;

public sealed record AuthResponse(
    string AccessToken,
    DateTime ExpiresAtUtc,
    AccountSummary Account);

public sealed record CsrfTokenResponse(string Token);
