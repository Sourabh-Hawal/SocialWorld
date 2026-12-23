using SocialWorld.Api.Explore;
using Xunit;

namespace SocialWorld.UnitTests;

public sealed class ExploreRulesTests
{
    [Fact]
    public void Explore_cursor_round_trips_score_and_position()
    {
        var original = new ExploreCursor(42, new DateTime(2026, 11, 23, 6, 30, 0, DateTimeKind.Utc), Guid.Parse("2e9f1d3d-8f6f-44f9-ae5e-0c4d46c5f3dc"));
        Assert.True(ExploreCursor.TryDecode(original.Encode(), out var decoded));
        Assert.Equal(original, decoded);
    }

    [Theory]
    [InlineData("")]
    [InlineData("!!")]
    [InlineData("not-a-cursor")]
    public void Explore_cursor_rejects_invalid_text(string text)
    {
        Assert.False(ExploreCursor.TryDecode(text, out _));
    }

    [Fact]
    public void Window_cutoffs_are_fixed_utc_offsets()
    {
        var now = new DateTime(2026, 11, 23, 12, 0, 0, DateTimeKind.Utc);
        Assert.Equal(now.AddDays(-14), ExploreRules.PopularCutoffUtc(now));
        Assert.Equal(now.AddDays(-7), ExploreRules.TrendCutoffUtc(now));
        Assert.Equal(10, ExploreRules.MaxTrends);
        Assert.Equal(10, ExploreRules.MaxSuggestions);
    }
}
