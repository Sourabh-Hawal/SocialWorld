using Microsoft.AspNetCore.DataProtection;
using SocialWorld.Api.Follows;
using SocialWorld.Api.Search;
using Xunit;

namespace SocialWorld.UnitTests;

public sealed class SearchRulesTests
{
    [Theory]
    [InlineData(" @Ｍａｙａ ", null, "users", "MAYA")]
    [InlineData("#cafe\u0301", "hashtags", "hashtags", "CAFÉ")]
    [InlineData("  calm \t world \n", "POSTS", "posts", "CALM WORLD")]
    [InlineData("%_[", "posts", "posts", "%_[")]
    public void Search_canonicalizes_context_and_treats_patterns_as_text(string text, string? type, string expectedType, string expected)
    {
        Assert.True(SearchRules.TryRead(text, type, out var input, out var errors));
        Assert.Empty(errors);
        Assert.Equal(expectedType, input.Type);
        Assert.Equal(expected, input.Canonical);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("a")]
    [InlineData("\u200bhi")]
    [InlineData("hi\0")]
    public void Invalid_queries_have_safe_field_errors(string? text)
    {
        Assert.False(SearchRules.TryRead(text, "users", out _, out var errors));
        Assert.True(errors.ContainsKey("q"));
    }

    [Fact]
    public void Bounds_apply_after_normalization_and_malformed_utf16_is_safe()
    {
        Assert.True(SearchRules.TryRead(new string('x', 80), "posts", out _, out _));
        Assert.False(SearchRules.TryRead(new string('x', 81), "posts", out _, out _));
        Assert.False(SearchRules.TryRead(new string('x', 513), "posts", out _, out _));
        Assert.False(SearchRules.TryRead("xx" + new string((char)0xd800, 1), "posts", out _, out _));
        Assert.False(SearchRules.TryRead("valid", "all", out _, out var errors));
        Assert.True(errors.ContainsKey("type"));
    }

    [Fact]
    public void Cursors_bind_query_type_route_account_and_limit_and_keep_precise_utc()
    {
        var paging = new SearchPaging(new EphemeralDataProtectionProvider());
        var viewer = Guid.NewGuid();
        var expected = new FollowCursor(new DateTime(2026, 11, 20, 12, 0, 0, DateTimeKind.Utc).AddTicks(7654321), Guid.NewGuid());
        var text = paging.Encode(expected, "search:posts", "CAFE", viewer, 20);
        Assert.True(paging.TryRead(text, null, "search:posts", "CAFE", viewer, out var decoded, out var take, out _));
        Assert.Equal(expected, decoded);
        Assert.Equal(20, take);
        foreach (var context in new[] { ("search:users", "CAFE", viewer, 20), ("hashtag-posts", "CAFE", viewer, 20),
                     ("search:posts", "OTHER", viewer, 20), ("search:posts", "CAFE", Guid.NewGuid(), 20), ("search:posts", "CAFE", viewer, 10) })
            Assert.False(paging.TryRead(text, context.Item4, context.Item1, context.Item2, context.Item3, out _, out _, out _));
        Assert.False(paging.TryRead(text + "tampered", 20, "search:posts", "CAFE", viewer, out _, out _, out _));
        var emptyId = paging.Encode(expected with { Id = Guid.Empty }, "search:posts", "CAFE", viewer, 20);
        Assert.False(paging.TryRead(emptyId, 20, "search:posts", "CAFE", viewer, out _, out _, out _));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("!!")]
    [InlineData("AAAA")]
    public void Invalid_cursors_do_not_throw(string cursor) =>
        Assert.False(new SearchPaging(new EphemeralDataProtectionProvider()).TryRead(cursor, 20, "search:users", "HI", Guid.NewGuid(), out _, out _, out _));

    [Theory]
    [InlineData(0)]
    [InlineData(51)]
    public void Page_bounds_are_rejected(int limit) =>
        Assert.False(new SearchPaging(new EphemeralDataProtectionProvider()).TryRead(null, limit, "search:posts", "HI", Guid.NewGuid(), out _, out _, out _));
}
