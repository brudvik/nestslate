using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace NestSlate.Infrastructure.Persistence;

/// <summary>
/// Identity maps passkey data as an owned JSON entity with a <c>string[]</c> inside; Oracle's MySQL provider supports
/// neither. The same data is stored as one JSON column through this converter instead (the fix Mimir uses).
/// </summary>
internal static class PasskeyDataJson
{
    private static readonly JsonSerializerOptions Options = new();

    /// <summary>Serialises <see cref="IdentityPasskeyData"/> to JSON text and back.</summary>
    public static readonly ValueConverter<IdentityPasskeyData, string> Converter = new(
        v => JsonSerializer.Serialize(v, Options),
        v => JsonSerializer.Deserialize<IdentityPasskeyData>(v, Options)!);

    /// <summary>Compares by JSON content, so EF Core notices changes such as a new signature counter.</summary>
    public static readonly ValueComparer<IdentityPasskeyData> Comparer = new(
        (a, b) => JsonSerializer.Serialize(a, Options) == JsonSerializer.Serialize(b, Options),
        v => JsonSerializer.Serialize(v, Options).GetHashCode(StringComparison.Ordinal),
        v => JsonSerializer.Deserialize<IdentityPasskeyData>(JsonSerializer.Serialize(v, Options), Options)!);
}
