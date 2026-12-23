using Microsoft.Extensions.Options;
using SocialWorld.Infrastructure.Media;
using Xunit;

namespace SocialWorld.UnitTests;

public sealed class LocalMediaFileStoreTests
{
    [Fact]
    public async Task Staged_bytes_round_trip_only_through_the_final_key()
    {
        var root = Path.Combine(Path.GetTempPath(), "SocialWorld.Unit", Guid.NewGuid().ToString("N"));
        try
        {
            var store = new LocalMediaFileStore(Options.Create(new MediaStorageOptions { Root = root }));
            var key = $"avatars/{Guid.NewGuid():N}/{Guid.NewGuid():N}";
            var content = new byte[] { 1, 2, 3, 4 };

            await store.StageAsync(key, content, CancellationToken.None);
            Assert.Null(await store.OpenReadAsync(key, CancellationToken.None));
            await store.FinalizeAsync(key, CancellationToken.None);
            await using (var stream = await store.OpenReadAsync(key, CancellationToken.None))
            {
                Assert.NotNull(stream);
                using var buffer = new MemoryStream();
                await stream!.CopyToAsync(buffer);
                Assert.Equal(content, buffer.ToArray());
            }

            await store.DeleteAsync(key, CancellationToken.None);
            Assert.Null(await store.OpenReadAsync(key, CancellationToken.None));
        }
        finally
        {
            if (Directory.Exists(root))
                Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task Post_keys_are_accepted_and_path_escapes_are_rejected()
    {
        var root = Path.Combine(Path.GetTempPath(), "SocialWorld.Unit", Guid.NewGuid().ToString("N"));
        try
        {
            var store = new LocalMediaFileStore(Options.Create(new MediaStorageOptions { Root = root }));
            var key = $"posts/{Guid.NewGuid():N}/{Guid.NewGuid():N}";
            await store.StageAsync(key, new byte[] { 9 }, CancellationToken.None);
            await store.FinalizeAsync(key, CancellationToken.None);
            await using var stream = await store.OpenReadAsync(key, CancellationToken.None);
            Assert.NotNull(stream);

            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                store.StageAsync("avatars/../secret", new byte[] { 1 }, CancellationToken.None));
        }
        finally
        {
            if (Directory.Exists(root))
                Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Storage_root_cannot_be_wwwroot()
    {
        var root = Path.Combine(Path.GetTempPath(), "wwwroot");
        Assert.Throws<InvalidOperationException>(() =>
            new LocalMediaFileStore(Options.Create(new MediaStorageOptions { Root = root })));
    }
}
