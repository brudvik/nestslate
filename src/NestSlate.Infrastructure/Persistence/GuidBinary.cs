using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace NestSlate.Infrastructure.Persistence;

/// <summary>
/// Guid ⇄ BINARY(16) in RFC 9562 (big-endian) byte order, so UUIDv7 values sort by creation time in MySQL.
/// .NET's default byte order is mixed-endian and would scatter new rows across the index. Same as Mimir.
/// </summary>
public static class GuidBinary
{
    public static byte[] ToBinary(Guid value) => value.ToByteArray(bigEndian: true);

    public static Guid FromBinary(byte[] bytes) => new(bytes, bigEndian: true);
}

public sealed class GuidToBinaryConverter() : ValueConverter<Guid, byte[]>(g => GuidBinary.ToBinary(g), b => GuidBinary.FromBinary(b));
