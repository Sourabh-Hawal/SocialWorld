using System.Buffers;
using System.Buffers.Binary;
using System.Buffers.Text;

namespace SocialWorld.Api.Follows;

/// <summary>Opaque keyset position: the row timestamp plus the tie-breaking id.</summary>
public readonly record struct FollowCursor(DateTime CreatedAtUtc, Guid Id)
{
    private const int EncodedBytes = 24;

    public string Encode()
    {
        Span<byte> bytes = stackalloc byte[EncodedBytes];
        BinaryPrimitives.WriteInt64BigEndian(bytes, CreatedAtUtc.Ticks);
        Id.TryWriteBytes(bytes[8..]);
        return Base64Url.EncodeToString(bytes);
    }

    public static bool TryDecode(string text, out FollowCursor cursor)
    {
        cursor = default;
        if (string.IsNullOrWhiteSpace(text) || text.Length > 64)
            return false;
        Span<byte> bytes = stackalloc byte[48];
        var status = Base64Url.DecodeFromChars(text, bytes, out var consumed, out var written);
        if (status != OperationStatus.Done || consumed != text.Length || written != EncodedBytes)
            return false;
        var ticks = BinaryPrimitives.ReadInt64BigEndian(bytes);
        if (ticks < DateTime.MinValue.Ticks || ticks > DateTime.MaxValue.Ticks)
            return false;
        cursor = new FollowCursor(new DateTime(ticks, DateTimeKind.Utc), new Guid(bytes[8..EncodedBytes]));
        return true;
    }
}

public static class FollowPaging
{
    public const int DefaultLimit = 20;
    public const int MaxLimit = 50;

    public static bool TryRead(
        string? cursorText,
        int? limit,
        out FollowCursor? cursor,
        out int take,
        out IReadOnlyDictionary<string, string[]> errors)
    {
        var problems = new Dictionary<string, string[]>(StringComparer.Ordinal);
        cursor = null;
        take = limit ?? DefaultLimit;
        if (take is < 1 or > MaxLimit)
            problems["limit"] = [$"Use a limit from 1 to {MaxLimit}."];
        if (cursorText is not null)
        {
            if (FollowCursor.TryDecode(cursorText, out var decoded))
                cursor = decoded;
            else
                problems["cursor"] = ["The cursor is not valid. Start again from the first page."];
        }

        errors = problems;
        return problems.Count == 0;
    }

    public static FollowPage<T> Page<T>(List<T> rows, int take, Func<T, FollowCursor> position)
    {
        var hasMore = rows.Count > take;
        if (hasMore)
            rows.RemoveAt(rows.Count - 1);
        var next = hasMore && rows.Count > 0 ? position(rows[^1]).Encode() : null;
        return new FollowPage<T>(rows, next, hasMore);
    }
}
