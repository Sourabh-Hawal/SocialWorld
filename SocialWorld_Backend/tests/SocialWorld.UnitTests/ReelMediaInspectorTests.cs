using System.Buffers.Binary;
using SocialWorld.Api.Reels;
using Xunit;

namespace SocialWorld.UnitTests;

public sealed class ReelMediaInspectorTests
{
    [Fact]
    public void Mp4_duration_is_read_and_bounded()
    {
        var media = ReelMediaInspector.Inspect(Mp4(60), "video/mp4", 60);
        Assert.NotNull(media);
        Assert.Equal("video/mp4", media.ContentType);
        Assert.Equal(60m, media.DurationSeconds);
    }

    [Fact]
    public void Duration_over_the_limit_is_rejected()
    {
        Assert.Null(ReelMediaInspector.Inspect(Mp4(61), "video/mp4", 60));
    }

    [Fact]
    public void Unknown_container_is_not_accepted_as_a_reel()
    {
        Assert.False(ReelMediaInspector.HasApprovedContainer("not-a-video"u8));
        Assert.Null(ReelMediaInspector.Inspect("not-a-video"u8, "video/mp4", 60));
    }

    private static byte[] Mp4(uint seconds)
    {
        var bytes = new byte[64];
        BinaryPrimitives.WriteUInt32BigEndian(bytes, 24);
        "ftyp"u8.CopyTo(bytes.AsSpan(4));
        "isom"u8.CopyTo(bytes.AsSpan(8));
        "mvhd"u8.CopyTo(bytes.AsSpan(24));
        BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(40), 1);
        BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(44), seconds);
        return bytes;
    }
}
