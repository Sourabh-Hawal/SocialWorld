using System.ComponentModel.DataAnnotations;

namespace SocialWorld.Api.Accounts;

public sealed class LoginRequest
{
    [Required, EmailAddress, StringLength(256)]
    public string Email { get; init; } = string.Empty;

    [Required, StringLength(128, MinimumLength = 12)]
    public string Password { get; init; } = string.Empty;
}

public sealed record LoginResult(AccountSummary Account);
