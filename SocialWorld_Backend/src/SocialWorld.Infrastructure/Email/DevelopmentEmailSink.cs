using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using SocialWorld.Application.Common.Email;

namespace SocialWorld.Infrastructure.Email;

/// <summary>
/// Development-only style sink that writes messages outside the repository and keeps a process-local copy for tests.
/// It deliberately does not log message bodies or reset URLs.
/// </summary>
public sealed class DevelopmentEmailSink(IConfiguration configuration, TimeProvider timeProvider) : IEmailSender
{
    private readonly ConcurrentQueue<EmailMessage> messages = new();

    public IReadOnlyCollection<EmailMessage> Messages => messages.ToArray();

    public string RootPath { get; } = ResolveRootPath(configuration);

    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(message);
        cancellationToken.ThrowIfCancellationRequested();
        messages.Enqueue(message);

        Directory.CreateDirectory(RootPath);
        var timestamp = timeProvider.GetUtcNow().UtcDateTime.ToString("yyyyMMddTHHmmssfffZ", System.Globalization.CultureInfo.InvariantCulture);
        var path = Path.Combine(RootPath, $"{timestamp}-{Guid.NewGuid():N}.json");
        await using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read,
            bufferSize: 4096, options: FileOptions.Asynchronous | FileOptions.SequentialScan);
        await JsonSerializer.SerializeAsync(stream, new StoredEmail(
            message.To, message.Subject, message.TextBody, timeProvider.GetUtcNow().UtcDateTime), cancellationToken: cancellationToken);
    }

    private static string ResolveRootPath(IConfiguration configuration)
    {
        var configured = configuration["Email:DevelopmentSinkPath"];
        if (!string.IsNullOrWhiteSpace(configured))
            return Path.GetFullPath(configured);

        return Path.Combine(Path.GetTempPath(), "SocialWorld", "mail");
    }

    private sealed record StoredEmail(string To, string Subject, string TextBody, DateTime SentAtUtc);
}
