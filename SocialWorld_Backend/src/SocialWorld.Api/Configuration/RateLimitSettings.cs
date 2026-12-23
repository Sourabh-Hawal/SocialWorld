namespace SocialWorld.Api.Configuration;

public sealed class RateLimitSettings
{
    public int PermitLimit { get; set; } = 120;
    public int WindowSeconds { get; set; } = 60;

    // Authentication and upload routes have substantially lower abuse budgets than
    // ordinary reads. They are deliberately configurable so a deployment can tune
    // limits without recompiling the API.
    public int AuthPermitLimit { get; set; } = 12;
    public int AuthWindowSeconds { get; set; } = 60;
    public int MediaPermitLimit { get; set; } = 30;
    public int MediaWindowSeconds { get; set; } = 60;

    public static bool IsValid(RateLimitSettings settings)
        => IsValidWindow(settings.PermitLimit, settings.WindowSeconds)
            && IsValidWindow(settings.AuthPermitLimit, settings.AuthWindowSeconds)
            && IsValidWindow(settings.MediaPermitLimit, settings.MediaWindowSeconds);

    private static bool IsValidWindow(int permitLimit, int windowSeconds)
        => permitLimit is >= 1 and <= 10_000 && windowSeconds is >= 1 and <= 3_600;
}
