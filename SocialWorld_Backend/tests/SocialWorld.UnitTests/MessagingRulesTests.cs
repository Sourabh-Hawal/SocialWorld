using SocialWorld.Api.Messaging;
using Xunit;

namespace SocialWorld.UnitTests;

public sealed class MessagingRulesTests
{
    [Theory]
    [InlineData("hello", "hello")]
    [InlineData("  hello\n", "hello")]
    [InlineData("こんにちは 👋", "こんにちは 👋")]
    [InlineData("line one\r\nline two\t", "line one\r\nline two")]
    public void Body_rules_trim_outer_whitespace_and_preserve_plain_text(string input, string expected)
    {
        Assert.True(MessageRules.TryBody(input, out var body));
        Assert.Equal(expected, body);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   \r\n\t")]
    [InlineData("\u0001control")]
    [InlineData("line\u0000break")]
    public void Body_rules_reject_empty_whitespace_and_control_text(string? input)
    {
        Assert.False(MessageRules.TryBody(input, out _));
    }

    [Fact]
    public void Body_rule_accepts_exactly_four_thousand_utf16_units()
    {
        var input = new string('a', 4000);
        Assert.True(MessageRules.TryBody(input, out var body));
        Assert.Equal(4000, body.Length);
    }

    [Fact]
    public void Body_rule_rejects_four_thousand_one_utf16_units()
    {
        Assert.False(MessageRules.TryBody(new string('a', 4001), out _));
    }

    [Theory]
    [InlineData("\uD83D\uDE00")]
    [InlineData("ok \uD83D\uDE80")]
    public void Body_rule_accepts_well_formed_surrogate_pairs(string input)
    {
        Assert.True(MessageRules.TryBody(input, out _));
    }

    [Fact]
    public void Body_rule_rejects_unpaired_surrogates()
    {
        Assert.False(MessageRules.TryBody(new string(['\uD83D']), out _));
        Assert.False(MessageRules.TryBody(new string(['\uDE00']), out _));
    }
}
