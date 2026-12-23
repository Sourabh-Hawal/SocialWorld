using Microsoft.AspNetCore.DataProtection;
using SocialWorld.Api.Engagement;
using SocialWorld.Api.Follows;
using Xunit;

namespace SocialWorld.UnitTests;

public sealed class EngagementRulesTests
{
    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData(" \t\r\n", false)]
    [InlineData("a", true)]
    [InlineData("  Hello world  ", true)]
    [InlineData("<script>alert('text')</script>", true)]
    public void Comment_body_is_trimmed_plain_text(string? value, bool valid)
    {
        Assert.Equal(valid, CommentRules.TryBody(value, out var body));
        Assert.Equal(value?.Trim() ?? "", body);
    }

    [Theory]
    [InlineData(2000, true)]
    [InlineData(2001, false)]
    public void Comment_length_matches_the_sql_bound(int length, bool valid) =>
        Assert.Equal(valid, CommentRules.TryBody(new string('a', length), out _));

    [Fact]
    public void Protected_cursor_round_trips_and_binds_all_collection_context()
    {
        var paging = new EngagementPaging(new EphemeralDataProtectionProvider());
        var caller = Guid.NewGuid();
        var post = Guid.NewGuid();
        var expected = new FollowCursor(new DateTime(2026, 11, 19, 9, 0, 0, DateTimeKind.Utc).AddTicks(1234567), Guid.NewGuid());
        var text = paging.Encode(expected, "comments", post, caller, 20);
        Assert.True(paging.TryRead(text, null, "comments", post, caller, out var decoded, out var take, out _));
        Assert.Equal(expected, decoded);
        Assert.Equal(20, take);
        foreach (var context in new[] { ("likes", post, (Guid?)caller, 20), ("comments", Guid.NewGuid(), (Guid?)caller, 20),
                     ("comments", post, (Guid?)Guid.NewGuid(), 20), ("comments", post, (Guid?)null, 20), ("comments", post, (Guid?)caller, 10) })
            Assert.False(paging.TryRead(text, context.Item4, context.Item1, context.Item2, context.Item3, out _, out _, out _));
        Assert.False(paging.TryRead(text + "tampered", 20, "comments", post, caller, out _, out _, out _));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("!!")]
    [InlineData("AAAA")]
    public void Malformed_cursor_is_a_safe_field_error(string text)
    {
        var paging = new EngagementPaging(new EphemeralDataProtectionProvider());
        Assert.False(paging.TryRead(text, 20, "saved", Guid.NewGuid(), Guid.NewGuid(), out _, out _, out var errors));
        Assert.Contains("cursor", errors.Keys);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(51)]
    [InlineData(-1)]
    public void Invalid_limit_is_a_safe_field_error(int limit)
    {
        var paging = new EngagementPaging(new EphemeralDataProtectionProvider());
        Assert.False(paging.TryRead(null, limit, "saved", Guid.NewGuid(), Guid.NewGuid(), out _, out _, out var errors));
        Assert.Contains("limit", errors.Keys);
    }
}
