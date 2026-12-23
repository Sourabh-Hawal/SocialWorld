using System.ComponentModel.DataAnnotations;

namespace SocialWorld.Api.Accounts;

public sealed class EmailRequest
{
    [Required, EmailAddress, StringLength(256)]
    public string Email { get; init; } = string.Empty;
}

public sealed class PasswordResetRequest : IValidatableObject
{
    [EmailAddress, StringLength(256)]
    public string? Email { get; init; }

    [StringLength(64)]
    public string? UserId { get; init; }

    [Required, StringLength(512, MinimumLength = 1)]
    public string Token { get; init; } = string.Empty;

    [Required, StringLength(128, MinimumLength = 12)]
    public string NewPassword { get; init; } = string.Empty;

    [Required, StringLength(128, MinimumLength = 12)]
    public string ConfirmPassword { get; init; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(Email) && string.IsNullOrWhiteSpace(UserId))
            yield return new ValidationResult("Email or userId is required.", [nameof(Email), nameof(UserId)]);
        if (!string.Equals(NewPassword, ConfirmPassword, StringComparison.Ordinal))
            yield return new ValidationResult("Passwords must match.", [nameof(ConfirmPassword)]);
    }
}

public sealed class ChangePasswordRequest : IValidatableObject
{
    [Required, StringLength(128, MinimumLength = 12)]
    public string CurrentPassword { get; init; } = string.Empty;

    [Required, StringLength(128, MinimumLength = 12)]
    public string NewPassword { get; init; } = string.Empty;

    [Required, StringLength(128, MinimumLength = 12)]
    public string ConfirmPassword { get; init; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!string.Equals(NewPassword, ConfirmPassword, StringComparison.Ordinal))
            yield return new ValidationResult("Passwords must match.", [nameof(ConfirmPassword)]);
    }
}

public sealed record PasswordRecoveryAcknowledgement(string Message);
