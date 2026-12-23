using System.ComponentModel.DataAnnotations;

namespace SocialWorld.Api.Accounts;

public sealed class VerificationRequest : IValidatableObject
{
    [EmailAddress, StringLength(256)]
    public string? Email { get; init; }

    [StringLength(64)]
    public string? UserId { get; init; }

    [Required, StringLength(512, MinimumLength = 1)]
    public string Token { get; init; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(Email) && string.IsNullOrWhiteSpace(UserId))
            yield return new ValidationResult("Email or userId is required.", [nameof(Email), nameof(UserId)]);
    }
}

public sealed record EmailVerificationAcknowledgement(string Message);
