using System.Security.Cryptography;
using System.Text;

namespace NestSlate.Application.Abstractions;

/// <summary>
/// A bearer secret: 32 random bytes (256 bits) as base64url, 43 characters. Used for invitation links and device
/// tokens. Only its SHA-256 hash is stored, so a copy of the database cannot be used to sign in or show a board.
/// </summary>
public static class SecretToken
{
    /// <summary>Makes a new token.</summary>
    /// <returns>The token.</returns>
    public static string New() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
        .TrimEnd('=').Replace('+', '-').Replace('/', '_');

    /// <summary>The hash stored for a token.</summary>
    /// <param name="token">The token.</param>
    /// <returns>SHA-256 of the token's text.</returns>
    public static byte[] Hash(string token) => SHA256.HashData(Encoding.ASCII.GetBytes(token ?? ""));

    /// <summary>Whether text looks like a token, before touching the database.</summary>
    /// <param name="token">The text to check.</param>
    /// <returns><c>true</c> for 43 base64url characters.</returns>
    public static bool IsWellFormed(string? token) =>
        token is { Length: 43 } && token.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_');
}
