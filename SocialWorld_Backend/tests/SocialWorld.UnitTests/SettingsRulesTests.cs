using SocialWorld.Api.Privacy;
using Xunit;

namespace SocialWorld.UnitTests;

public sealed class SettingsRulesTests
{
    [Theory]
    [InlineData("system", "system")]
    [InlineData("light", "light")]
    [InlineData(" Dark ", "dark")]
    [InlineData("LIGHT", "light")]
    public void Known_themes_are_normalized(string supplied, string expected)
    {
        Assert.True(SettingsRules.TryNormalize(new UpdateSettingsRequest { Theme = supplied }, out var theme, out var errors));
        Assert.Equal(expected, theme);
        Assert.Empty(errors);
    }

    [Theory]
    [InlineData("")]
    [InlineData("blue")]
    [InlineData("dark mode")]
    [InlineData("systém")]
    public void Unknown_themes_are_rejected(string supplied)
    {
        Assert.False(SettingsRules.TryNormalize(new UpdateSettingsRequest { Theme = supplied }, out var theme, out var errors));
        Assert.Null(theme);
        Assert.Equal(["theme"], errors.Keys);
    }

    [Fact]
    public void Privacy_alone_is_a_valid_change()
    {
        Assert.True(SettingsRules.TryNormalize(new UpdateSettingsRequest { IsPrivate = false }, out var theme, out _));
        Assert.Null(theme);
    }

    [Fact]
    public void An_empty_change_is_rejected()
    {
        Assert.False(SettingsRules.TryNormalize(new UpdateSettingsRequest(), out _, out var errors));
        Assert.Equal(["settings"], errors.Keys);
    }
}
