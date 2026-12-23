using SocialWorld.Api.Posts;

namespace SocialWorld.Api.Search;

public sealed record SearchUserView(Guid UserId, string Username, string DisplayName, string? AvatarUrl, bool IsPrivate);
public sealed record HashtagView(string Name, int PostCount);
public sealed record SearchPage(string Type, string Query, IReadOnlyList<SearchUserView> Users,
    IReadOnlyList<HashtagView> Hashtags, IReadOnlyList<PostView> Posts, string? NextCursor, bool HasMore);
public sealed record SearchInput(string Type, string Text, string Canonical);
