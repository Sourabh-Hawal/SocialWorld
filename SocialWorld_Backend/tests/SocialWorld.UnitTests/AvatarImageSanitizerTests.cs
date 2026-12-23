using SocialWorld.Api.Profiles;
using SocialWorld.Application.Media;
using Xunit;

namespace SocialWorld.UnitTests;

public sealed class AvatarImageSanitizerTests
{
    private const string OnePixelPng =
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==";

    [Fact]
    public void Png_is_accepted_and_stays_stable()
    {
        var source = Convert.FromBase64String(OnePixelPng);
        var image = AvatarImageSanitizer.Inspect(source);

        Assert.Equal("image/png", image.ContentType);
        Assert.Equal(1, image.Width);
        Assert.Equal(1, image.Height);
        Assert.Equal(image.Bytes, AvatarImageSanitizer.Inspect(image.Bytes).Bytes);
    }

    [Theory]
    [InlineData("PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciPjwvc3ZnPg==")]
    [InlineData("PCFET0NUWVBFIGh0bWw+PGh0bWw+PC9odG1sPg==")]
    [InlineData("R0lGODlhAQABAIAAAAAAAP///yH5BAEAAAAALAAAAAABAAEAAAIBRAA7")]
    public void Non_image_payloads_are_rejected(string base64)
    {
        var exception = Assert.Throws<AvatarImageRejectedException>(() =>
            AvatarImageSanitizer.Inspect(Convert.FromBase64String(base64)));
        Assert.Equal(AvatarRejection.Unsupported, exception.Reason);
    }

    [Fact]
    public void Truncated_png_is_corrupt()
    {
        var exception = Assert.Throws<AvatarImageRejectedException>(() =>
            AvatarImageSanitizer.Inspect([137, 80, 78, 71, 13, 10, 26, 10, 0, 0, 0, 1]));
        Assert.Equal(AvatarRejection.Corrupt, exception.Reason);
    }

    [Fact]
    public void Jpeg_metadata_is_removed_and_dimensions_are_read()
    {
        byte[] source =
        [
            0xFF, 0xD8,
            0xFF, 0xE1, 0x00, 0x0A, 0x45, 0x78, 0x69, 0x66, 0x00, 0x00, 0x00, 0x00,
            0xFF, 0xC0, 0x00, 0x0B, 0x08, 0x00, 0x01, 0x00, 0x01, 0x01, 0x01, 0x11, 0x00,
            0xFF, 0xDA, 0x00, 0x08, 0x01, 0x01, 0x00, 0x00, 0x3F, 0x00,
            0x11, 0xFF, 0x00, 0x22,
            0xFF, 0xD9
        ];

        var image = AvatarImageSanitizer.Inspect(source);

        Assert.Equal("image/jpeg", image.ContentType);
        Assert.Equal(1, image.Width);
        Assert.Equal(1, image.Height);
        Assert.True(image.Bytes.AsSpan().IndexOf("Exif"u8) < 0);
        Assert.True(image.Bytes.AsSpan().IndexOf(new byte[] { 0x11, 0xFF, 0x00, 0x22 }) >= 0);
    }

    [Fact]
    public void Oversized_jpeg_dimensions_are_rejected()
    {
        byte[] source =
        [
            0xFF, 0xD8,
            0xFF, 0xC0, 0x00, 0x0B, 0x08, 0x13, 0x88, 0x13, 0x88, 0x01, 0x01, 0x11, 0x00,
            0xFF, 0xDA, 0x00, 0x08, 0x01, 0x01, 0x00, 0x00, 0x3F, 0x00,
            0xFF, 0xD9
        ];

        var exception = Assert.Throws<AvatarImageRejectedException>(() => AvatarImageSanitizer.Inspect(source));
        Assert.Equal(AvatarRejection.Dimensions, exception.Reason);
    }

    [Fact]
    public void Oversized_png_dimensions_are_rejected()
    {
        var header = new byte[13];
        header[0] = 0x00;
        header[1] = 0x00;
        header[2] = 0x13;
        header[3] = 0x88;
        header[4] = 0x00;
        header[5] = 0x00;
        header[6] = 0x00;
        header[7] = 0x01;
        header[8] = 8;
        header[9] = 2;
        var chunk = new byte[8 + header.Length + 4];
        chunk[3] = 13;
        chunk[4] = (byte)'I';
        chunk[5] = (byte)'H';
        chunk[6] = (byte)'D';
        chunk[7] = (byte)'R';
        header.CopyTo(chunk.AsSpan(8));
        var crc = Crc32(chunk.AsSpan(4, 4 + header.Length));
        chunk[^4] = (byte)(crc >> 24);
        chunk[^3] = (byte)(crc >> 16);
        chunk[^2] = (byte)(crc >> 8);
        chunk[^1] = (byte)crc;
        var source = new byte[8 + chunk.Length];
        source[0] = 137;
        source[1] = 80;
        source[2] = 78;
        source[3] = 71;
        source[4] = 13;
        source[5] = 10;
        source[6] = 26;
        source[7] = 10;
        chunk.CopyTo(source.AsSpan(8));

        var exception = Assert.Throws<AvatarImageRejectedException>(() => AvatarImageSanitizer.Inspect(source));
        Assert.Equal(AvatarRejection.Dimensions, exception.Reason);
    }

    private static uint Crc32(ReadOnlySpan<byte> data)
    {
        var crc = 0xFFFFFFFFu;
        foreach (var value in data)
        {
            crc ^= value;
            for (var bit = 0; bit < 8; bit++)
                crc = (crc & 1) == 0 ? crc >> 1 : (crc >> 1) ^ 0xEDB88320u;
        }

        return ~crc;
    }
}
