using System.Buffers.Binary;
using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;

namespace SocialWorld.Api.Feed;

public readonly record struct FeedPosition(DateTime CreatedAtUtc, Guid Id);

/// <summary>Authenticated, versioned cursor bound to the caller and page size.</summary>
public sealed class FeedPaging(IDataProtectionProvider provider)
{
    public const int DefaultLimit = 20;
    public const int MaxLimit = 50;
    private readonly IDataProtector protector = provider.CreateProtector("SocialWorld.HomeFeed.v1");

    public string Encode(FeedPosition position, Guid viewerId, int limit)
    {
        var payload = new byte[44];
        viewerId.TryWriteBytes(payload.AsSpan(0, 16));
        BinaryPrimitives.WriteInt32BigEndian(payload.AsSpan(16, 4), limit);
        BinaryPrimitives.WriteInt64BigEndian(payload.AsSpan(20, 8), position.CreatedAtUtc.Ticks);
        position.Id.TryWriteBytes(payload.AsSpan(28, 16));
        return System.Buffers.Text.Base64Url.EncodeToString(protector.Protect(payload));
    }

    public bool TryRead(string? text, int? limit, Guid viewerId,
        out FeedPosition? position, out int take, out IReadOnlyDictionary<string, string[]> errors)
    {
        position = null;
        take = limit ?? DefaultLimit;
        var problems = new Dictionary<string, string[]>(StringComparer.Ordinal);
        if (take is < 1 or > MaxLimit)
            problems["limit"] = [$"Use a limit from 1 to {MaxLimit}."];
        if (text is not null)
        {
            if (TryDecode(text, viewerId, take, out var decoded))
                position = decoded;
            else
                problems["cursor"] = ["The cursor is invalid for this feed or limit. Start again from the first page."];
        }
        errors = problems;
        return problems.Count == 0;
    }

    private bool TryDecode(string text, Guid viewerId, int limit, out FeedPosition position)
    {
        position = default;
        if (string.IsNullOrWhiteSpace(text) || text.Length > 512)
            return false;
        try
        {
            var bytes = protector.Unprotect(System.Buffers.Text.Base64Url.DecodeFromChars(text));
            if (bytes.Length != 44 || new Guid(bytes.AsSpan(0, 16)) != viewerId
                || BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(16, 4)) != limit)
                return false;
            var ticks = BinaryPrimitives.ReadInt64BigEndian(bytes.AsSpan(20, 8));
            var id = new Guid(bytes.AsSpan(28, 16));
            if (ticks < DateTime.MinValue.Ticks || ticks > DateTime.MaxValue.Ticks || id == Guid.Empty)
                return false;
            position = new FeedPosition(new DateTime(ticks, DateTimeKind.Utc), id);
            return true;
        }
        catch (Exception exception) when (exception is CryptographicException or FormatException)
        {
            return false;
        }
    }
}
