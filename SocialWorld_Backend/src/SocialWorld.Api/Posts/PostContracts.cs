using SocialWorld.Api.Engagement;

namespace SocialWorld.Api.Posts;

public sealed record PostMediaView(Guid AssetId, int Position, string? AltText, string Url, string ContentType, int? Width, int? Height, decimal? DurationSeconds = null);

public sealed record PostTagView(Guid UserId, string Username, string DisplayName);

public sealed record PostView(
    Guid Id,
    Guid UserId,
    string Username,
    string DisplayName,
    string Kind,
    string? Caption,
    string? Location,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    bool IsArchived,
    string? Version,
    IReadOnlyList<PostMediaView> Media,
    IReadOnlyList<string> Hashtags,
    IReadOnlyList<PostTagView> UserTags,
    PostEngagement? Engagement = null,
    int ViewCount = 0);

public sealed record UpdatePostRequest(string? Caption, string? Location, IReadOnlyList<string>? Hashtags, IReadOnlyList<Guid>? TaggedUserIds);

public abstract record PostCommandResult
{
    private PostCommandResult()
    {
    }

    public sealed record Ok(PostView Post) : PostCommandResult;
    public sealed record Created(PostView Post) : PostCommandResult;
    public sealed record Invalid(IReadOnlyDictionary<string, string[]> Errors) : PostCommandResult;
    public sealed record NotFound : PostCommandResult;
    public sealed record Unavailable : PostCommandResult;
    public sealed record Stale : PostCommandResult;
    public sealed record Conflict : PostCommandResult;
    public sealed record TooLarge : PostCommandResult;
    public sealed record UnsupportedMedia : PostCommandResult;
    public sealed record CorruptImage : PostCommandResult;
    public sealed record RejectedDimensions : PostCommandResult;
    public sealed record Removed : PostCommandResult;
}
