using SocialWorld.Api.Configuration;
using Xunit;

namespace SocialWorld.UnitTests;

public sealed class RateLimitSettingsTests
{
    [Fact]
    public void Default_windows_are_valid_and_have_abuse_specific_budgets()
    {
        var settings = new RateLimitSettings();

        Assert.True(RateLimitSettings.IsValid(settings));
        Assert.True(settings.AuthPermitLimit < settings.PermitLimit);
        Assert.True(settings.MediaPermitLimit < settings.PermitLimit);
    }

    [Theory]
    [InlineData(0, 60, 12, 60, 30, 60)]
    [InlineData(120, 0, 12, 60, 30, 60)]
    [InlineData(120, 60, 0, 60, 30, 60)]
    [InlineData(120, 60, 12, 3601, 30, 60)]
    [InlineData(120, 60, 12, 60, 10001, 60)]
    public void Every_policy_rejects_out_of_range_values(
        int permit, int window, int authPermit, int authWindow, int mediaPermit, int mediaWindow)
    {
        Assert.False(RateLimitSettings.IsValid(new RateLimitSettings
        {
            PermitLimit = permit,
            WindowSeconds = window,
            AuthPermitLimit = authPermit,
            AuthWindowSeconds = authWindow,
            MediaPermitLimit = mediaPermit,
            MediaWindowSeconds = mediaWindow
        }));
    }

    [Fact]
    public void Policies_allow_the_documented_upper_bound()
    {
        Assert.True(RateLimitSettings.IsValid(new RateLimitSettings
        {
            PermitLimit = 10_000,
            WindowSeconds = 3_600,
            AuthPermitLimit = 10_000,
            AuthWindowSeconds = 3_600,
            MediaPermitLimit = 10_000,
            MediaWindowSeconds = 3_600
        }));
    }
}
