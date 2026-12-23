using System.ComponentModel.DataAnnotations;

namespace SocialWorld.Api.Engagement;

public sealed record PostEngagement(int LikeCount, int CommentCount, bool IsLiked, bool IsSaved);
public sealed record LikerView(Guid UserId, string Username, string DisplayName, DateTime CreatedAtUtc);
public sealed record CommentView(Guid Id, Guid PostId, Guid? UserId, string? Username, string? DisplayName,
    Guid? ParentCommentId, string? Body, DateTime CreatedAtUtc, DateTime UpdatedAtUtc,
    string? Version, bool IsDeleted, int LikeCount, bool IsLiked);
public sealed record CreateCommentRequest([Required, StringLength(2000, MinimumLength = 1)] string Body, Guid? ParentCommentId = null);
public sealed record EditCommentRequest([Required, StringLength(2000, MinimumLength = 1)] string Body);

public enum InteractionStatus { Ok, NotFound, Unavailable, InvalidParent, Stale, Conflict }
public sealed record CommentResult(InteractionStatus Status, CommentView? Comment = null);

public static class CommentRules
{
    public static bool TryBody(string? value, out string body)
    {
        body = value?.Trim() ?? "";
        return body.Length is >= 1 and <= 2000;
    }
}
