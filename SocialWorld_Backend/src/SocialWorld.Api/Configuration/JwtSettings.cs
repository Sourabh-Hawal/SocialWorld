namespace SocialWorld.Api.Configuration;

public sealed class JwtSettings
{
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public string SigningKey { get; set; } = string.Empty;

    public static bool HasStrongKey(JwtSettings settings)
    {
        if (string.IsNullOrWhiteSpace(settings.SigningKey)) return false;
        try { return Convert.FromBase64String(settings.SigningKey).Length >= 32; }
        catch (FormatException) { return false; }
    }
}
