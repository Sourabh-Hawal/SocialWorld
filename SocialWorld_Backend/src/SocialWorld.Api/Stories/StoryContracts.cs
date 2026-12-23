namespace SocialWorld.Api.Stories;

public sealed record StoryMediaDto(
    Guid AssetId,
    string Kind,
    string Url,
    string ContentType,
    long ByteLength,
    int? Width,
    int? Height,
    decimal? DurationSeconds);

public sealed record StoryDto(
    Guid Id,
    Guid UserId,
    string Username,
    string DisplayName,
    DateTime CreatedAtUtc,
    DateTime ExpiresAtUtc,
    IReadOnlyList<StoryMediaDto> Media,
    int ViewerCount,
    bool HasViewed);

public sealed record StoryViewerDto(
    Guid UserId,
    string Username,
    string DisplayName,
    DateTime ViewedAtUtc);

public abstract record StoryCommandResult
{
    private StoryCommandResult() { }

    public sealed record Created(StoryDto Story) : StoryCommandResult;
    public sealed record Removed : StoryCommandResult;
    public sealed record NotFound : StoryCommandResult;
    public sealed record Unavailable : StoryCommandResult;
    public sealed record TooLarge : StoryCommandResult;
    public sealed record UnsupportedMedia : StoryCommandResult;
    public sealed record CorruptMedia : StoryCommandResult;
    public sealed record RejectedDimensions : StoryCommandResult;
    public sealed record Invalid(IReadOnlyDictionary<string, string[]> Errors) : StoryCommandResult;
}

