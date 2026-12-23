using SocialWorld.Api.Posts;
using SocialWorld.Application.Posts;
using Xunit;

namespace SocialWorld.UnitTests;

public sealed class HashtagRulesTests
{
    [Theory]
    [InlineData("  #cafe\u0301  ", "caf\u00e9", "CAF\u00c9")]
    [InlineData("  \uff03Caf\u00e9  ", "Caf\u00e9", "CAF\u00c9")]
    [InlineData("\uff33\uff4f\uff43\uff49\uff41\uff4c", "Social", "SOCIAL")]
    [InlineData("\u2460\u2163", "1IV", "1IV")]
    [InlineData("\u0926\u0941\u0928\u093f\u092f\u093e", "\u0926\u0941\u0928\u093f\u092f\u093e", "\u0926\u0941\u0928\u093f\u092f\u093e")]
    [InlineData("_123", "_123", "_123")]
    [InlineData("\U00010428", "\U00010428", "\U00010400")]
    public void Unicode_normalization_retains_display_and_defines_ordinal_identity(string input, string name, string key)
    {
        Assert.True(HashtagRules.TryNormalize(input, out var tag));
        Assert.Equal(name, tag.Name);
        Assert.Equal(key, tag.NormalizedName);
        Assert.True(HashtagRules.TryNormalize(tag.Name, out var repeated));
        Assert.Equal(tag, repeated);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("#")]
    [InlineData("##double")]
    [InlineData("\uff03#double")]
    [InlineData("#\uff03double")]
    [InlineData("\u0301leadingMark")]
    [InlineData("white space")]
    [InlineData("punctuation!")]
    [InlineData("\u200bhidden")]
    public void Invalid_tokens_return_validation_failure(string? input) => Assert.False(HashtagRules.TryNormalize(input, out _));

    [Fact]
    public void Malformed_surrogates_are_validation_errors_without_normalization_exceptions()
    {
        Assert.False(HashtagRules.TryNormalize(new string((char)0xd800, 1), out _));
        Assert.False(HashtagRules.TryNormalize(new string((char)0xdc00, 1), out _));
    }

    [Fact]
    public void Length_is_bounded_in_normalized_UTF16_units_without_truncating()
    {
        Assert.True(HashtagRules.TryNormalize(new string('a', 100), out _));
        Assert.False(HashtagRules.TryNormalize(new string('a', 101), out _));
        var astral = string.Concat(Enumerable.Repeat("\U00010428", 50));
        Assert.True(HashtagRules.TryNormalize(astral, out _));
        Assert.False(HashtagRules.TryNormalize(astral + "a", out _));
        // Compatibility decomposition can expand the stored value beyond its input length.
        Assert.False(HashtagRules.TryNormalize(new string('\ufb03', 34), out _));
    }

    [Fact]
    public void Caption_extraction_respects_unicode_word_boundaries_and_preserves_complete_candidates()
    {
        var caption = "#start hello#inside mail#address.test ##double \u0928#inside (\u0023\u0926\u0941\u0928\u093f\u092f\u093e), #cafe\u0301! #\U00010428 #_end #\u0301invalid #";
        Assert.Equal(["start", "\u0926\u0941\u0928\u093f\u092f\u093e", "cafe\u0301", "\U00010428", "_end"], HashtagRules.Extract(caption));
        Assert.Empty(HashtagRules.Extract(null));
        Assert.Empty(HashtagRules.Extract(""));
        Assert.Equal(["last"], HashtagRules.Extract("ends with #last"));
    }

    [Fact]
    public void Caption_and_explicit_tags_are_deduplicated_using_the_shared_identity()
    {
        Assert.True(PostFieldRules.TryNormalize("An outing #cafe\u0301 #\uff33\uff4f\uff43\uff49\uff41\uff4c #\u0926\u0941\u0928\u093f\u092f\u093e", null,
            ["CAF\u00c9", "Social"], null, out var fields, out var errors));
        Assert.Empty(errors);
        Assert.Equal(["CAF\u00c9", "SOCIAL", "\u0926\u0941\u0928\u093f\u092f\u093e"], fields.Hashtags.Select(tag => tag.Normalized));
        Assert.Equal("An outing #cafe\u0301 #\uff33\uff4f\uff43\uff49\uff41\uff4c #\u0926\u0941\u0928\u093f\u092f\u093e", fields.Caption);
    }

    [Fact]
    public void Combined_distinct_limit_and_complete_caption_token_length_are_enforced()
    {
        var explicitTags = Enumerable.Range(0, 30).Select(index => "tag" + index).ToArray();
        Assert.True(PostFieldRules.TryNormalize("#TAG0", null, explicitTags, null, out var fields, out _));
        Assert.Equal(30, fields.Hashtags.Count);
        Assert.False(PostFieldRules.TryNormalize("#oneMore", null, explicitTags, null, out _, out var tooMany));
        Assert.True(tooMany.ContainsKey("hashtags"));
        Assert.False(PostFieldRules.TryNormalize("#" + new string('x', 101), null, null, null, out _, out var tooLong));
        Assert.True(tooLong.ContainsKey("hashtags"));
    }
}
