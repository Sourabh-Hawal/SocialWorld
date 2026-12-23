namespace SocialWorld.Api.Configuration;

public sealed class CorsSettings
{
    public string[] AllowedOrigins { get; set; } = [];

    public static bool HasExactOrigins(CorsSettings settings)
        => settings.AllowedOrigins is not null && settings.AllowedOrigins.All(origin =>
            !string.IsNullOrWhiteSpace(origin) && origin == origin.Trim() && !origin.Any(char.IsControl)
            && !origin.Contains('*') && !origin.EndsWith('/')
            && Uri.TryCreate(origin, UriKind.Absolute, out var uri)
            && uri.Scheme is "https" or "http" && uri.AbsolutePath == "/"
            && uri.Query.Length == 0 && uri.Fragment.Length == 0 && uri.UserInfo.Length == 0);
}
