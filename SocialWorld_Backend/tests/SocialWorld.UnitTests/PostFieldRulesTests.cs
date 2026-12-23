using SocialWorld.Api.Posts;
using Xunit;

namespace SocialWorld.UnitTests;

public sealed class PostFieldRulesTests
{
    [Fact]
    public void Caption_location_hashtags_and_tags_are_normalized()
    {
        var tagged = Guid.NewGuid();
        var valid = PostFieldRules.TryNormalize(
            "  Hello world  ",
            "  Pune  ",
            ["#Social", "social", "World_1"],
            [tagged, tagged, Guid.Empty],
            out var fields,
            out var errors);

        Assert.True(valid);
        Assert.Empty(errors);
        Assert.Equal("Hello world", fields.Caption);
        Assert.Equal("Pune", fields.Location);
        Assert.Equal(["Social", "World_1"], fields.Hashtags.Select(tag => tag.Name).ToArray());
        Assert.Equal([tagged], fields.TaggedUserIds.ToArray());
    }

    [Fact]
    public void Blank_and_oversized_fields_are_rejected()
    {
        var valid = PostFieldRules.TryNormalize(
            "   ",
            new string('l', 101),
            Enumerable.Repeat("tag", 31).ToArray(),
            Enumerable.Range(0, 21).Select(_ => Guid.NewGuid()).ToArray(),
            out _,
            out var errors);

        Assert.False(valid);
        Assert.True(errors.ContainsKey("caption"));
        Assert.True(errors.ContainsKey("location"));
        Assert.True(errors.ContainsKey("hashtags"));
        Assert.True(errors.ContainsKey("taggedUserIds"));
    }

    [Theory]
    [InlineData("bad-tag")]
    [InlineData("")]
    [InlineData("spaces not ok")]
    public void Invalid_hashtags_are_rejected(string hashtag)
    {
        var valid = PostFieldRules.TryNormalize(null, null, [hashtag], null, out _, out var errors);

        Assert.False(valid);
        Assert.True(errors.ContainsKey("hashtags"));
    }
}
