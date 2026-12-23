using SocialWorld.Api.Posts;
using SocialWorld.Api.Search;

namespace SocialWorld.Api.Explore;

public sealed record ExploreSuggestionView(
    Guid UserId,
    string Username,
    string DisplayName,
    string? AvatarUrl,
    int RecentPublicPostCount);

public sealed record ExplorePage(
    IReadOnlyList<PostView> Posts,
    IReadOnlyList<HashtagView> Hashtags,
    IReadOnlyList<ExploreSuggestionView> Suggestions,
    string? NextCursor,
    bool HasMore);
