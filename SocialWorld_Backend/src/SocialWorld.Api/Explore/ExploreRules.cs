using System.Buffers;
using System.Buffers.Binary;
using System.Buffers.Text;
using SocialWorld.Api.Follows;

namespace SocialWorld.Api.Explore;

/// <summary>
/// Deterministic Explore ranking for Phase 13.
/// Popular posts: public discovery posts from the last 14 UTC days, ordered by eligible like count,
/// then CreatedAtUtc, then Id (all descending). Trending hashtags: public associations in the last
/// 7 UTC days, ordered by count descending then normalized name ascending, top 10. Suggested users:
/// public accounts the viewer does not follow or block, with at least one public discovery post in
/// the popular window, ordered by that post count, then CreatedAtUtc, then Id (descending), top 10.
/// Trends and suggestions are returned only on the first popular-posts page.
/// </summary>
public static class ExploreRules
{
    public const int PopularWindowDays = 14;
    public const int TrendWindowDays = 7;
    public const int MaxTrends = 10;
    public const int MaxSuggestions = 10;
    public const int DefaultLimit = FollowPaging.DefaultLimit;
    public const int MaxLimit = FollowPaging.MaxLimit;

    public static DateTime PopularCutoffUtc(DateTime utcNow) =>
        DateTime.SpecifyKind(utcNow.AddDays(-PopularWindowDays), DateTimeKind.Utc);

    public static DateTime TrendCutoffUtc(DateTime utcNow) =>
        DateTime.SpecifyKind(utcNow.AddDays(-TrendWindowDays), DateTimeKind.Utc);
}

/// <summary>Keyset for popular posts: like score plus the created/id tie-breakers.</summary>
public readonly record struct ExploreCursor(int Score, DateTime CreatedAtUtc, Guid Id)
{
    private const int EncodedBytes = 28;

    public string Encode()
    {
        Span<byte> bytes = stackalloc byte[EncodedBytes];
        BinaryPrimitives.WriteInt32BigEndian(bytes, Score);
        BinaryPrimitives.WriteInt64BigEndian(bytes[4..], CreatedAtUtc.Ticks);
        Id.TryWriteBytes(bytes[12..]);
        return Base64Url.EncodeToString(bytes);
    }

    public static bool TryDecode(string text, out ExploreCursor cursor)
    {
        cursor = default;
        if (string.IsNullOrWhiteSpace(text) || text.Length > 64)
            return false;
        Span<byte> bytes = stackalloc byte[48];
        var status = Base64Url.DecodeFromChars(text, bytes, out var consumed, out var written);
        if (status != OperationStatus.Done || consumed != text.Length || written != EncodedBytes)
            return false;
        var score = BinaryPrimitives.ReadInt32BigEndian(bytes);
        if (score < 0)
            return false;
        var ticks = BinaryPrimitives.ReadInt64BigEndian(bytes[4..]);
        if (ticks < DateTime.MinValue.Ticks || ticks > DateTime.MaxValue.Ticks)
            return false;
        cursor = new ExploreCursor(score, new DateTime(ticks, DateTimeKind.Utc), new Guid(bytes[12..EncodedBytes]));
        return cursor.Id != Guid.Empty;
    }
}
