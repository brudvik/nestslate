using NestSlate.Domain.Common;

namespace NestSlate.Domain.Photos;

/// <summary>
/// Checks that a file is a JPEG picture and reads its size from the frame header, without decoding it. Anything else
/// (HTML, scripts, other formats renamed) is refused, so a photo can only ever be served as <c>image/jpeg</c>.
/// </summary>
public static class Jpeg
{
    /// <summary>Reads the size of a JPEG file.</summary>
    /// <param name="data">The file.</param>
    /// <returns>Width and height in pixels.</returns>
    /// <exception cref="DomainException"><c>photo.too_large</c> or <c>photo.invalid</c>.</exception>
    public static (int Width, int Height) Read(ReadOnlySpan<byte> data)
    {
        if (data.Length > FamilyPhoto.MaxBytes) throw new DomainException("photo.too_large");
        if (data.Length < 4 || data[0] != 0xFF || data[1] != 0xD8) throw new DomainException("photo.invalid");
        var i = 2;
        while (i + 4 <= data.Length)
        {
            if (data[i] != 0xFF) throw new DomainException("photo.invalid");
            var marker = data[i + 1];
            if (marker == 0xFF) { i++; continue; }
            if (marker is 0xD8 or 0x01 || marker is >= 0xD0 and <= 0xD7) { i += 2; continue; }
            if (marker is 0xD9 or 0xDA) break;
            var length = (data[i + 2] << 8) | data[i + 3];
            if (length < 2 || i + 2 + length > data.Length) throw new DomainException("photo.invalid");
            // Start-of-frame markers (baseline, progressive and the rarer kinds) carry the size; C4, C8 and CC do not.
            if (marker is >= 0xC0 and <= 0xCF and not 0xC4 and not 0xC8 and not 0xCC)
            {
                if (length < 7) throw new DomainException("photo.invalid");
                var height = (data[i + 5] << 8) | data[i + 6];
                var width = (data[i + 7] << 8) | data[i + 8];
                if (width is < 1 or > FamilyPhoto.MaxSide || height is < 1 or > FamilyPhoto.MaxSide) throw new DomainException("photo.invalid");
                return (width, height);
            }
            i += 2 + length;
        }
        throw new DomainException("photo.invalid");
    }
}
