using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace NestSlate.Infrastructure.Persistence;

/// <summary>
/// Guid ⇄ BINARY(16) in RFC 9562 (big-endian) byte order, so UUIDv7 values sort by creation time in MySQL.
/// .NET's default byte order is mixed-endian and would scatter new rows across the index. Same as Mimir.
/// </summary>
public static class GuidBinary
{
    /// <summary>Converts a Guid to its 16 big-endian bytes.</summary>
    /// <param name="value">The Guid.</param>
    /// <returns>The bytes to store.</returns>
    public static byte[] ToBinary(Guid value) => value.ToByteArray(bigEndian: true);

    /// <summary>Reads a Guid from 16 big-endian bytes.</summary>
    /// <param name="bytes">The stored bytes.</param>
    /// <returns>The Guid.</returns>
    public static Guid FromBinary(byte[] bytes) => new(bytes, bigEndian: true);
}

/// <summary>EF Core value converter applying <see cref="GuidBinary"/> to every Guid property.</summary>
public sealed class GuidToBinaryConverter() : ValueConverter<Guid, byte[]>(g => GuidBinary.ToBinary(g), b => GuidBinary.FromBinary(b));
