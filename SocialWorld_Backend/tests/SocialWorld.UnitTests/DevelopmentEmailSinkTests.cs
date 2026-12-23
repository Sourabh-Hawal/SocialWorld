using System.Text.Json;
using Microsoft.Extensions.Configuration;
using SocialWorld.Application.Common.Email;
using SocialWorld.Infrastructure.Email;
using Xunit;

namespace SocialWorld.UnitTests;

public sealed class DevelopmentEmailSinkTests
{
    [Fact]
    public async Task Sink_keeps_a_process_copy_and_writes_the_message_to_the_configured_temp_root()
    {
        var root = Path.Combine(Path.GetTempPath(), "SocialWorld", "unit-tests", Guid.NewGuid().ToString("N"));
        try
        {
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Email:DevelopmentSinkPath"] = root
                })
                .Build();
            var sink = new DevelopmentEmailSink(configuration, TimeProvider.System);
            var message = new EmailMessage("ada@example.test", "Verify", "opaque-token-body");

            await sink.SendAsync(message, CancellationToken.None);

            Assert.Contains(message, sink.Messages);
            var files = Directory.GetFiles(root, "*.json");
            Assert.Single(files);
            using var document = JsonDocument.Parse(await File.ReadAllTextAsync(files[0]));
            Assert.Equal("ada@example.test", document.RootElement.GetProperty("To").GetString());
            Assert.Equal("Verify", document.RootElement.GetProperty("Subject").GetString());
            Assert.Equal("opaque-token-body", document.RootElement.GetProperty("TextBody").GetString());
            Assert.True(document.RootElement.TryGetProperty("SentAtUtc", out _));
        }
        finally
        {
            if (Directory.Exists(root))
                Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task Sink_honors_cancellation_before_creating_a_message()
    {
        var root = Path.Combine(Path.GetTempPath(), "SocialWorld", "unit-tests", Guid.NewGuid().ToString("N"));
        try
        {
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Email:DevelopmentSinkPath"] = root
                })
                .Build();
            var sink = new DevelopmentEmailSink(configuration, TimeProvider.System);
            using var cancellation = new CancellationTokenSource();
            cancellation.Cancel();

            await Assert.ThrowsAsync<OperationCanceledException>(() =>
                sink.SendAsync(new EmailMessage("ada@example.test", "Verify", "body"), cancellation.Token));

            Assert.Empty(sink.Messages);
            Assert.False(Directory.Exists(root));
        }
        finally
        {
            if (Directory.Exists(root))
                Directory.Delete(root, recursive: true);
        }
    }
}
