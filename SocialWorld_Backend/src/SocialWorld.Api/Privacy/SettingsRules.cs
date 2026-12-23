using SocialWorld.Infrastructure.Persistence.Follows;

namespace SocialWorld.Api.Privacy;

public static class SettingsRules
{
    public static bool TryNormalize(
        UpdateSettingsRequest request,
        out string? theme,
        out IReadOnlyDictionary<string, string[]> errors)
    {
        theme = null;
        var problems = new Dictionary<string, string[]>(StringComparer.Ordinal);
        if (request.IsPrivate is null && request.Theme is null)
            problems["settings"] = ["Change at least one setting."];

        if (request.Theme is not null)
        {
            var candidate = request.Theme.Trim().ToLowerInvariant();
            if (Array.IndexOf(UserSettings.Themes, candidate) < 0)
                problems["theme"] = ["Theme must be system, light, or dark."];
            else
                theme = candidate;
        }

        errors = problems;
        return problems.Count == 0;
    }
}
