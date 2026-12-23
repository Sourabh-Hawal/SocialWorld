using SocialWorld.Infrastructure.Identity;

namespace SocialWorld.Infrastructure.Persistence.Posts;

public static class PostKind
{
    public const byte Image = 0;
    public const byte Reel = 1;
}

public sealed class Post
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public byte Kind { get; set; }
    public string? Caption { get; set; }
    public string? Location { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public DateTime? ArchivedAtUtc { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public byte[] RowVersion { get; set; } = [];

    public ApplicationUser User { get; set; } = null!;
    public ICollection<PostMedia> Media { get; set; } = new List<PostMedia>();
    public ICollection<PostHashtag> Hashtags { get; set; } = new List<PostHashtag>();
    public ICollection<PostUserTag> UserTags { get; set; } = new List<PostUserTag>();
}

public sealed class PostMedia
{
    public Guid Id { get; set; }
    public Guid PostId { get; set; }
    public Guid AssetId { get; set; }
    public int Position { get; set; }
    public string? AltText { get; set; }
    public DateTime CreatedAtUtc { get; set; }

    public Post Post { get; set; } = null!;
    public Profiles.MediaAsset Asset { get; set; } = null!;
}

public sealed class Hashtag
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string NormalizedName { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; }

    public ICollection<PostHashtag> Posts { get; set; } = new List<PostHashtag>();
}

public sealed class PostHashtag
{
    public Guid PostId { get; set; }
    public Guid HashtagId { get; set; }

    public Post Post { get; set; } = null!;
    public Hashtag Hashtag { get; set; } = null!;
}

public sealed class PostUserTag
{
    public Guid PostId { get; set; }
    public Guid TaggedUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; }

    public Post Post { get; set; } = null!;
    public ApplicationUser TaggedUser { get; set; } = null!;
}
