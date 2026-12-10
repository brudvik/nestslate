using NestSlate.Domain.Common;
using NestSlate.Domain.Photos;

namespace NestSlate.Domain.Tests;

/// <summary>Only JPEG files within the limits are accepted, and their size is read from the frame header.</summary>
public sealed class JpegTests
{
    /// <summary>A minimal JPEG: start, an APP0 segment, a frame header, then the end.</summary>
    public static byte[] Make(int width, int height, byte frame = 0xC0) =>
    [
        0xFF, 0xD8,
        0xFF, 0xE0, 0x00, 0x06, (byte)'J', (byte)'F', (byte)'I', (byte)'F',
        0xFF, frame, 0x00, 0x0B, 0x08, (byte)(height >> 8), (byte)height, (byte)(width >> 8), (byte)width, 0x01, 0x01, 0x11, 0x00,
        0xFF, 0xD9,
    ];

    [Theory]
    [InlineData(1920, 1080, 0xC0)]
    [InlineData(800, 1200, 0xC2)]
    public void Reads_the_size(int width, int height, byte frame) => Assert.Equal((width, height), Jpeg.Read(Make(width, height, frame)));

    [Fact]
    public void Refuses_other_files()
    {
        Assert.Equal("photo.invalid", Assert.Throws<DomainException>(() => Jpeg.Read("<html>"u8)).Code);
        Assert.Equal("photo.invalid", Assert.Throws<DomainException>(() => Jpeg.Read(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0, 0 })).Code);
        Assert.Equal("photo.invalid", Assert.Throws<DomainException>(() => Jpeg.Read(Make(5000, 100))).Code);
        Assert.Equal("photo.invalid", Assert.Throws<DomainException>(() => Jpeg.Read(Make(100, 100)[..12])).Code);
    }

    [Fact]
    public void Refuses_large_files()
    {
        var big = new byte[FamilyPhoto.MaxBytes + 1];
        Assert.Equal("photo.too_large", Assert.Throws<DomainException>(() => Jpeg.Read(big)).Code);
    }
}
