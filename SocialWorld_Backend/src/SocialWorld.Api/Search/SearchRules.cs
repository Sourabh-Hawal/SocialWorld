using System.Globalization;
using System.Text;

namespace SocialWorld.Api.Search;

public static class SearchRules
{
    public const int MinLength = 2;
    public const int MaxLength = 80;

    public static bool TryRead(string? text, string? type, out SearchInput input,
        out IReadOnlyDictionary<string, string[]> errors)
    {
        var problems = new Dictionary<string, string[]>(StringComparer.Ordinal);
        var kind = type is null ? "users" : type.Trim().ToLowerInvariant();
        if (kind is not ("users" or "hashtags" or "posts"))
            problems["type"] = ["Choose users, hashtags or posts."];
        var normalized = "";
        if (text is { Length: <= 512 })
        {
            try
            {
                normalized = text.Normalize(NormalizationForm.FormKC).Trim();
                if (normalized.StartsWith('@') && kind == "users"
                    || normalized.StartsWith('#') && kind is "hashtags" or "posts")
                    normalized = normalized[1..].Trim();
                normalized = string.Join(" ", normalized.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
                if (normalized.EnumerateRunes().Any(rune => Rune.GetUnicodeCategory(rune) is UnicodeCategory.Control or UnicodeCategory.Format))
                    normalized = "";
            }
            catch (ArgumentException) { normalized = ""; }
        }
        var canonical = normalized.ToUpperInvariant();
        if (normalized.Length is < MinLength or > MaxLength || canonical.Length is < MinLength or > MaxLength)
            problems["q"] = [$"Search with {MinLength} to {MaxLength} characters."];
        input = new SearchInput(kind, normalized, canonical);
        errors = problems;
        return problems.Count == 0;
    }
}
