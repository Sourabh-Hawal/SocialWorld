namespace SocialWorld.Api.Profiles;

public static class ProfileFieldRules
{
    public const int DisplayNameMinimum = 2;
    public const int DisplayNameMaximum = 80;
    public const int BioMaximum = 500;
    public const int WebsiteMaximum = 2048;
    public const int LocationMaximum = 100;

    public static bool TryNormalize(
        string? displayName,
        string? bio,
        string? website,
        string? location,
        out ProfileFields fields,
        out IReadOnlyDictionary<string, string[]> errors)
    {
        var map = new Dictionary<string, string[]>(StringComparer.Ordinal);
        var name = displayName?.Trim() ?? "";
        if (name.Length is < DisplayNameMinimum or > DisplayNameMaximum)
            map["displayName"] = [$"Display name must be {DisplayNameMinimum} to {DisplayNameMaximum} characters."];

        fields = new ProfileFields(
            name,
            NormalizeOptional(bio, BioMaximum, "bio", "Bio", map),
            NormalizeWebsite(website, map),
            NormalizeOptional(location, LocationMaximum, "location", "Location", map));
        errors = map;
        return map.Count == 0;
    }

    private static string? NormalizeOptional(
        string? value, int maximum, string key, string label, Dictionary<string, string[]> errors)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        var trimmed = value.Trim();
        if (trimmed.Length > maximum)
        {
            errors[key] = [$"{label} must be {maximum} characters or fewer."];
            return null;
        }

        return trimmed;
    }

    private static string? NormalizeWebsite(string? value, Dictionary<string, string[]> errors)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        var trimmed = value.Trim();
        if (trimmed.Length > WebsiteMaximum)
        {
            errors["website"] = [$"Website must be {WebsiteMaximum} characters or fewer."];
            return null;
        }

        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri)
            || !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)
            || !string.IsNullOrEmpty(uri.UserInfo)
            || string.IsNullOrEmpty(uri.Host))
        {
            errors["website"] = ["Enter an https website without a username or password."];
            return null;
        }

        return trimmed;
    }
}

public readonly record struct ProfileFields(string DisplayName, string? Bio, string? Website, string? Location);
