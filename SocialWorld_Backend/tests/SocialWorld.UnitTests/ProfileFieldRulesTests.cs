using SocialWorld.Api.Profiles;
using Xunit;

namespace SocialWorld.UnitTests;

public sealed class ProfileFieldRulesTests
{
    [Fact]
    public void Https_website_and_blank_optional_fields_are_accepted()
    {
        var valid = ProfileFieldRules.TryNormalize(
            "  Ada Lovelace  ", "  ", " https://example.com/notes ", "  ", out var fields, out var errors);

        Assert.True(valid);
        Assert.Empty(errors);
        Assert.Equal("Ada Lovelace", fields.DisplayName);
        Assert.Null(fields.Bio);
        Assert.Equal("https://example.com/notes", fields.Website);
        Assert.Null(fields.Location);
    }

    [Theory]
    [InlineData("http://example.com")]
    [InlineData("https://user:secret@example.com/path")]
    [InlineData("javascript:alert(1)")]
    public void Unsafe_websites_are_rejected(string website)
    {
        var valid = ProfileFieldRules.TryNormalize("Ada Lovelace", null, website, null, out _, out var errors);

        Assert.False(valid);
        Assert.Contains("https", errors["website"][0], StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Display_name_bio_and_location_lengths_are_enforced()
    {
        var valid = ProfileFieldRules.TryNormalize(
            "A", new string('b', 501), null, new string('l', 101), out _, out var errors);

        Assert.False(valid);
        Assert.True(errors.ContainsKey("displayName"));
        Assert.True(errors.ContainsKey("bio"));
        Assert.True(errors.ContainsKey("location"));
    }
}
