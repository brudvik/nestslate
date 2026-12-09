using System.Security.Cryptography;
using System.Text;

namespace NestSlate.Application.Pairing;

/// <summary>
/// The code a display shows while waiting to be connected: 8 characters from an alphabet without 0/O and 1/I, shown as
/// <c>ABCD-EFGH</c>. 40 bits, five minutes and rate limits make guessing pointless; the code also only lets a
/// signed-in family member find the request, never read anything. Only its SHA-256 hash is stored.
/// </summary>
public static class PairingCode
{
    /// <summary>The 32 characters a code is made of.</summary>
    public const string Alphabet = "23456789ABCDEFGHJKLMNPQRSTUVWXYZ";

    /// <summary>Makes a new code.</summary>
    /// <returns>The code, formatted <c>ABCD-EFGH</c>.</returns>
    public static string New()
    {
        var chars = RandomNumberGenerator.GetItems<char>(Alphabet, 8);
        return $"{new string(chars, 0, 4)}-{new string(chars, 4, 4)}";
    }

    /// <summary>The code as typed, reduced to its 8 characters: upper case, without spaces and dashes.</summary>
    /// <param name="code">What the person typed or scanned.</param>
    /// <returns>The normalised code, or <c>null</c> when it cannot be a code.</returns>
    public static string? Normalize(string? code)
    {
        var compact = new string((code ?? "").Where(c => c is not (' ' or '-')).ToArray()).ToUpperInvariant();
        return compact.Length == 8 && compact.All(Alphabet.Contains) ? compact : null;
    }

    /// <summary>The code shown to people.</summary>
    /// <param name="normalized">A normalised code.</param>
    /// <returns><c>ABCD-EFGH</c>.</returns>
    public static string Format(string normalized) => $"{normalized[..4]}-{normalized[4..]}";

    /// <summary>The hash stored for a code.</summary>
    /// <param name="normalized">A normalised code.</param>
    /// <returns>SHA-256 of the code.</returns>
    public static byte[] Hash(string normalized) => SHA256.HashData(Encoding.ASCII.GetBytes(normalized));
}
