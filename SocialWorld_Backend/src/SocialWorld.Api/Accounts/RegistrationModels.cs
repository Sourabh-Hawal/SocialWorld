using System.ComponentModel.DataAnnotations;

namespace SocialWorld.Api.Accounts;

public sealed class RegistrationRequest : IValidatableObject
{
    [Required, StringLength(80, MinimumLength = 2)]
    public string DisplayName { get; init; } = string.Empty;

    [Required, StringLength(30, MinimumLength = 3)]
    public string Username { get; init; } = string.Empty;

    [Required, EmailAddress, StringLength(256)]
    public string Email { get; init; } = string.Empty;

    [Required, StringLength(128, MinimumLength = 12)]
    public string Password { get; init; } = string.Empty;

    [Required, StringLength(128, MinimumLength = 12)]
    public string ConfirmPassword { get; init; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!string.IsNullOrWhiteSpace(Username) && !Username.All(character =>
                character is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or '_'))
        {
            yield return new ValidationResult(
                "Username may contain only letters, numbers and underscores.", [nameof(Username)]);
        }

        if (!string.Equals(Password, ConfirmPassword, StringComparison.Ordinal))
        {
            yield return new ValidationResult("Passwords must match.", [nameof(ConfirmPassword)]);
        }
    }
}

public sealed record AccountSummary(
    Guid Id,
    string Username,
    string Email,
    string DisplayName,
    bool EmailConfirmed,
    string Role);
