using SocialWorld.Api.Posts;

namespace SocialWorld.Api.Reels;

public sealed record ReelPage(IReadOnlyList<PostView> Items, string? NextCursor, bool HasMore);

public abstract record ReelCommandResult
{
    private ReelCommandResult() { }
    public sealed record Created(PostView Reel) : ReelCommandResult;
    public sealed record Invalid(IReadOnlyDictionary<string, string[]> Errors) : ReelCommandResult;
    public sealed record TooLarge : ReelCommandResult;
    public sealed record UnsupportedMedia : ReelCommandResult;
    public sealed record CorruptMedia : ReelCommandResult;
    public sealed record InvalidDuration : ReelCommandResult;
    public sealed record NotFound : ReelCommandResult;
    public sealed record Unavailable : ReelCommandResult;
    public sealed record Recorded : ReelCommandResult;
}

public static class ReelMediaInspector
{
    public static bool HasApprovedContainer(ReadOnlySpan<byte> bytes) => LooksLikeMp4(bytes) || LooksLikeWebm(bytes);

    public static ReelMediaInfo? Inspect(ReadOnlySpan<byte> bytes, string? declaredContentType, int maxDurationSeconds)
    {
        if (bytes.Length < 16) return null;
        if (LooksLikeMp4(bytes))
        {
            var duration = ReadMp4Duration(bytes);
            if (duration is null || duration <= 0 || duration > maxDurationSeconds) return null;
            return new ReelMediaInfo(bytes.ToArray(), "video/mp4", duration.Value);
        }
        if (LooksLikeWebm(bytes))
        {
            // EBML duration parsing is intentionally bounded to the common Duration element.
            // A missing duration is rejected so an upload cannot bypass the reel limit.
            var duration = ReadWebmDuration(bytes);
            if (duration is null || duration <= 0 || duration > maxDurationSeconds) return null;
            return new ReelMediaInfo(bytes.ToArray(), "video/webm", duration.Value);
        }
        return null;
    }

    private static bool LooksLikeMp4(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length < 16 || !bytes[4..8].SequenceEqual("ftyp"u8)) return false;
        var brand = bytes[8..12];
        return brand.SequenceEqual("isom"u8) || brand.SequenceEqual("iso2"u8)
            || brand.SequenceEqual("mp41"u8) || brand.SequenceEqual("mp42"u8)
            || brand.SequenceEqual("avc1"u8) || brand.SequenceEqual("av01"u8)
            || brand.SequenceEqual("M4V "u8);
    }

    private static bool LooksLikeWebm(ReadOnlySpan<byte> bytes) =>
        bytes.Length >= 4 && bytes[..4].SequenceEqual(new byte[] { 0x1A, 0x45, 0xDF, 0xA3 })
        && (bytes.IndexOf("webm"u8) >= 0 || bytes.IndexOf("matroska"u8) >= 0);

    private static decimal? ReadMp4Duration(ReadOnlySpan<byte> bytes)
    {
        var marker = "mvhd"u8;
        var index = bytes.IndexOf(marker);
        if (index < 0) return null;
        if (index + 24 > bytes.Length) return null;
        var version = bytes[index + 4];
        try
        {
            if (version == 0)
            {
                var timescale = System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(bytes[(index + 16)..]);
                var duration = System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(bytes[(index + 20)..]);
                return timescale == 0 ? null : (decimal)duration / timescale;
            }
            if (version == 1 && index + 36 <= bytes.Length)
            {
                var timescale = System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(bytes[(index + 28)..]);
                var duration = System.Buffers.Binary.BinaryPrimitives.ReadUInt64BigEndian(bytes[(index + 32)..]);
                return timescale == 0 ? null : (decimal)duration / timescale;
            }
        }
        catch (ArgumentOutOfRangeException) { }
        return null;
    }

    private static decimal? ReadWebmDuration(ReadOnlySpan<byte> bytes)
    {
        // EBML stores duration as a float. Locate the Segment Info Duration element (0x4489)
        // and accept IEEE-754 single/double precision values in seconds.
        var marker = new byte[] { 0x44, 0x89 };
        var index = bytes.IndexOf(marker);
        if (index < 0 || index + 4 >= bytes.Length) return null;
        var length = bytes[index + 2] & 0x7f;
        if (length is not (4 or 8) || index + 3 + length > bytes.Length) return null;
        try
        {
            if (length == 4)
                return (decimal)BitConverter.Int32BitsToSingle(System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(bytes[(index + 3)..]));
            return (decimal)BitConverter.Int64BitsToDouble(System.Buffers.Binary.BinaryPrimitives.ReadInt64BigEndian(bytes[(index + 3)..]));
        }
        catch (Exception exception) when (exception is ArgumentOutOfRangeException or OverflowException) { return null; }
    }
}

public sealed record ReelMediaInfo(byte[] Bytes, string ContentType, decimal DurationSeconds);
