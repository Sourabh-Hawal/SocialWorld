using SocialWorld.Infrastructure.Identity;

namespace SocialWorld.Infrastructure.Persistence.Profiles;

public static class MediaProcessingStatus
{
    public const byte Staged = 0;
    public const byte Finalized = 1;
}

public sealed class MediaAsset
{
    public Guid Id { get; set; }
    public Guid OwnerUserId { get; set; }
    public string StorageKey { get; set; } = "";
    public string ContentType { get; set; } = "";
    public long ByteLength { get; set; }
    public int? Width { get; set; }
    public int? Height { get; set; }
    public decimal? DurationSeconds { get; set; }
    public byte ProcessingStatus { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public byte[] RowVersion { get; set; } = [];

    public ApplicationUser Owner { get; set; } = null!;
}
