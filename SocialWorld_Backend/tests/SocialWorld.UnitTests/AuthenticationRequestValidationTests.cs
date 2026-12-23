using System.ComponentModel.DataAnnotations;
using SocialWorld.Api.Accounts;
using Xunit;

namespace SocialWorld.UnitTests;

public sealed class AuthenticationRequestValidationTests
{
    [Fact]
    public void Registration_accepts_a_valid_request()
    {
        var request = new RegistrationRequest
        {
            DisplayName = "Ada Lovelace",
            Username = "ada_lovelace",
            Email = "ada@example.test",
            Password = "correct-horse-battery",
            ConfirmPassword = "correct-horse-battery"
        };

        Assert.Empty(Validate(request));
    }

    [Fact]
    public void Registration_accepts_the_documented_minimum_lengths()
    {
        var request = new RegistrationRequest
        {
            DisplayName = "Al",
            Username = "abc",
            Email = "al@example.test",
            Password = new string('p', 12),
            ConfirmPassword = new string('p', 12)
        };

        Assert.Empty(Validate(request));
    }

    [Fact]
    public void Registration_accepts_the_documented_maximum_lengths()
    {
        var request = new RegistrationRequest
        {
            DisplayName = new string('D', 80),
            Username = new string('u', 30),
            Email = "max@example.test",
            Password = new string('p', 128),
            ConfirmPassword = new string('p', 128)
        };

        Assert.Empty(Validate(request));
    }

    [Theory]
    [InlineData("A", "abc", "password-123", "DisplayName")]
    [InlineData("Ada Lovelace", "ab", "password-123", "Username")]
    [InlineData("Ada Lovelace", "abc", "password-1", "Password")]
    public void Registration_rejects_values_outside_documented_length_bounds(
        string displayName,
        string username,
        string password,
        string expectedMember)
    {
        var request = new RegistrationRequest
        {
            DisplayName = displayName,
            Username = username,
            Email = "ada@example.test",
            Password = password,
            ConfirmPassword = password
        };

        Assert.Contains(Validate(request), error =>
            error.MemberNames.Contains(expectedMember, StringComparer.Ordinal));
    }

    [Fact]
    public void Registration_rejects_values_over_documented_maximum_lengths()
    {
        var overlongDisplayName = new RegistrationRequest
        {
            DisplayName = new string('D', 81),
            Username = "ada_lovelace",
            Email = "ada@example.test",
            Password = "password-123",
            ConfirmPassword = "password-123"
        };
        var overlongUsername = new RegistrationRequest
        {
            DisplayName = "Ada Lovelace",
            Username = new string('u', 31),
            Email = "ada@example.test",
            Password = "password-123",
            ConfirmPassword = "password-123"
        };
        var overlongPassword = new RegistrationRequest
        {
            DisplayName = "Ada Lovelace",
            Username = "ada_lovelace",
            Email = "ada@example.test",
            Password = new string('p', 129),
            ConfirmPassword = new string('p', 129)
        };

        Assert.Contains(Validate(overlongDisplayName), error =>
            error.MemberNames.Contains(nameof(RegistrationRequest.DisplayName), StringComparer.Ordinal));
        Assert.Contains(Validate(overlongUsername), error =>
            error.MemberNames.Contains(nameof(RegistrationRequest.Username), StringComparer.Ordinal));
        Assert.Contains(Validate(overlongPassword), error =>
            error.MemberNames.Contains(nameof(RegistrationRequest.Password), StringComparer.Ordinal));
    }

    [Theory]
    [InlineData("ada-lovelace")]
    [InlineData("ada lovelace")]
    [InlineData("ada@example")]
    public void Registration_rejects_usernames_outside_the_account_character_policy(string username)
    {
        var request = new RegistrationRequest
        {
            DisplayName = "Ada Lovelace",
            Username = username,
            Email = "ada@example.test",
            Password = "correct-horse-battery",
            ConfirmPassword = "correct-horse-battery"
        };

        Assert.Contains(Validate(request), error => error.MemberNames.Contains(nameof(RegistrationRequest.Username)));
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("abcdefghijklmnopqrstuvwxyz12345")]
    public void Registration_enforces_username_length_boundaries(string username)
    {
        var request = new RegistrationRequest
        {
            DisplayName = "Ada Lovelace",
            Username = username,
            Email = "ada@example.test",
            Password = "correct-horse-battery",
            ConfirmPassword = "correct-horse-battery"
        };

        var errors = Validate(request).ToArray();
        if (username.Length is >= 3 and <= 30)
            Assert.DoesNotContain(errors, error => error.MemberNames.Contains(nameof(RegistrationRequest.Username)));
        else
            Assert.Contains(errors, error => error.MemberNames.Contains(nameof(RegistrationRequest.Username)));
    }

    [Fact]
    public void Password_requests_reject_values_shorter_than_twelve_characters()
    {
        var request = new ChangePasswordRequest
        {
            CurrentPassword = "short",
            NewPassword = "short",
            ConfirmPassword = "short"
        };

        Assert.Contains(Validate(request), error => error.MemberNames.Contains(nameof(ChangePasswordRequest.NewPassword)));
    }

    [Fact]
    public void Registration_rejects_mismatched_password_confirmation()
    {
        var request = new RegistrationRequest
        {
            DisplayName = "Ada Lovelace",
            Username = "ada_lovelace",
            Email = "ada@example.test",
            Password = "correct-horse-battery",
            ConfirmPassword = "different-password"
        };

        Assert.Contains(Validate(request), error => error.MemberNames.Contains(nameof(RegistrationRequest.ConfirmPassword)));
    }

    [Fact]
    public void Password_reset_requires_one_account_identifier_and_matching_passwords()
    {
        var request = new PasswordResetRequest
        {
            Token = "opaque-token",
            NewPassword = "correct-horse-battery",
            ConfirmPassword = "different-password"
        };

        var errors = Validate(request).ToArray();
        Assert.Contains(errors, error => error.MemberNames.Contains(nameof(PasswordResetRequest.Email)));
        Assert.Contains(errors, error => error.MemberNames.Contains(nameof(PasswordResetRequest.UserId)));
        Assert.Contains(errors, error => error.MemberNames.Contains(nameof(PasswordResetRequest.ConfirmPassword)));
    }

    [Fact]
    public void Password_reset_accepts_email_or_user_id_when_passwords_match()
    {
        var byEmail = new PasswordResetRequest
        {
            Email = "ada@example.test",
            Token = "opaque-token",
            NewPassword = "correct-horse-battery",
            ConfirmPassword = "correct-horse-battery"
        };
        var byUserId = new PasswordResetRequest
        {
            UserId = Guid.NewGuid().ToString(),
            Token = "opaque-token",
            NewPassword = "correct-horse-battery",
            ConfirmPassword = "correct-horse-battery"
        };

        Assert.Empty(Validate(byEmail));
        Assert.Empty(Validate(byUserId));
    }

    [Fact]
    public void Change_password_rejects_mismatched_confirmation()
    {
        var request = new ChangePasswordRequest
        {
            CurrentPassword = "current-password",
            NewPassword = "correct-horse-battery",
            ConfirmPassword = "different-password"
        };

        Assert.Contains(Validate(request), error => error.MemberNames.Contains(nameof(ChangePasswordRequest.ConfirmPassword)));
    }

    [Fact]
    public void Verification_requires_an_account_identifier()
    {
        var request = new VerificationRequest { Token = "opaque-token" };

        Assert.Contains(Validate(request), error =>
            error.MemberNames.Contains(nameof(VerificationRequest.Email))
            && error.MemberNames.Contains(nameof(VerificationRequest.UserId)));
    }

    [Fact]
    public void Login_and_email_requests_enforce_required_email_format_and_length()
    {
        var login = new LoginRequest { Email = "not-an-email", Password = "short" };
        var email = new EmailRequest { Email = "not-an-email" };

        Assert.NotEmpty(Validate(login));
        Assert.NotEmpty(Validate(email));
    }

    private static IEnumerable<ValidationResult> Validate(object request)
    {
        var context = new ValidationContext(request);
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(request, context, results, validateAllProperties: true);
        return results;
    }
}
