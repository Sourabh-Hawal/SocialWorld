using SocialWorld.Application.Posts;

namespace SocialWorld.Api.Posts;

public static class PostFieldRules
{
    public const int MaxCaptionLength = 2200;
    public const int MaxLocationLength = 100;
    public const int MaxHashtags = 30;
    public const int MaxUserTags = 20;
    public const int MaxAltTextLength = 500;

    public static bool TryNormalize(
        string? caption,
        string? location,
        IReadOnlyList<string>? hashtags,
        IReadOnlyList<Guid>? taggedUserIds,
        out NormalizedPostFields fields,
        out IReadOnlyDictionary<string, string[]> errors)
    {
        var problems = new Dictionary<string, string[]>(StringComparer.Ordinal);
        string? nextCaption = null;
        if (caption is not null)
        {
            var trimmed = caption.Trim();
            if (trimmed.Length == 0)
                problems["caption"] = ["Caption cannot be blank. Clear it instead."];
            else if (trimmed.Length > MaxCaptionLength)
                problems["caption"] = [$"Caption must be {MaxCaptionLength} characters or fewer."];
            else
                nextCaption = trimmed;
        }

        string? nextLocation = null;
        if (location is not null)
        {
            var trimmed = location.Trim();
            if (trimmed.Length == 0)
                problems["location"] = ["Location cannot be blank. Clear it instead."];
            else if (trimmed.Length > MaxLocationLength)
                problems["location"] = [$"Location must be {MaxLocationLength} characters or fewer."];
            else
                nextLocation = trimmed;
        }

        var nextHashtags = new List<(string Name, string Normalized)>();
        if (hashtags is { Count: > MaxHashtags })
            problems["hashtags"] = [$"Use at most {MaxHashtags} hashtags."];
        else
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var raw in (hashtags ?? []).Concat(HashtagRules.Extract(nextCaption)))
            {
                if (!HashtagRules.TryNormalize(raw, out var tag))
                {
                    problems["hashtags"] = ["Hashtags use 1 to 100 Unicode letters, numbers, combining marks, or underscores, starting with a letter, number, or underscore."];
                    break;
                }

                if (seen.Add(tag.NormalizedName))
                    nextHashtags.Add((tag.Name, tag.NormalizedName));
                if (nextHashtags.Count > MaxHashtags)
                {
                    problems["hashtags"] = [$"Use at most {MaxHashtags} distinct hashtags across the caption and hashtag list."];
                    break;
                }
            }
        }

        var nextTags = new List<Guid>();
        if (taggedUserIds is not null)
        {
            if (taggedUserIds.Count > MaxUserTags)
                problems["taggedUserIds"] = [$"Tag at most {MaxUserTags} people."];
            else
            {
                var seen = new HashSet<Guid>();
                foreach (var id in taggedUserIds)
                {
                    if (id == Guid.Empty || !seen.Add(id))
                        continue;
                    nextTags.Add(id);
                }
            }
        }

        fields = new NormalizedPostFields(nextCaption, nextLocation, nextHashtags, nextTags);
        errors = problems;
        return problems.Count == 0;
    }

    public sealed record NormalizedPostFields(
        string? Caption,
        string? Location,
        IReadOnlyList<(string Name, string Normalized)> Hashtags,
        IReadOnlyList<Guid> TaggedUserIds);
}
