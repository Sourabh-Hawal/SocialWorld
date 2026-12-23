using SocialWorld.Infrastructure.Identity;
using SocialWorld.Infrastructure.Persistence.Posts;

namespace SocialWorld.Infrastructure.Persistence.Engagement;

public sealed class PostLike
{
    public Guid PostId { get; set; }
    public Guid UserId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public Post Post { get; set; } = null!;
    public ApplicationUser User { get; set; } = null!;
}

public sealed class SavedPost
{
    public Guid UserId { get; set; }
    public Guid PostId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public Post Post { get; set; } = null!;
    public ApplicationUser User { get; set; } = null!;
}

public sealed class Comment
{
    public Guid Id { get; set; }
    public Guid PostId { get; set; }
    public Guid UserId { get; set; }
    public Guid? ParentCommentId { get; set; }
    public string Body { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public Post Post { get; set; } = null!;
    public ApplicationUser User { get; set; } = null!;
    public Comment? Parent { get; set; }
}

public sealed class CommentLike
{
    public Guid CommentId { get; set; }
    public Guid UserId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public Comment Comment { get; set; } = null!;
    public ApplicationUser User { get; set; } = null!;
}
