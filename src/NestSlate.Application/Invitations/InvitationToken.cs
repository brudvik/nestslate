using System.Security.Cryptography;
using System.Text;

namespace NestSlate.Application.Invitations;

/// <summary>
/// The secret in an invitation link: 32 random bytes as base64url (43 characters). Only its SHA-256 hash is stored.
/// </summary>
public static class InvitationToken
{
    /// <summary>Makes a new token.</summary>
    /// <returns>The token for the link.</returns>
    public static string New() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
        .TrimEnd('=').Replace('+', '-').Replace('/', '_');

    /// <summary>The hash stored for a token.</summary>
    /// <param name="token">The token from the link.</param>
    /// <returns>SHA-256 of the token's text.</returns>
    public static byte[] Hash(string token) => SHA256.HashData(Encoding.ASCII.GetBytes(token ?? ""));

    /// <summary>Whether text looks like a token, before touching the database.</summary>
    /// <param name="token">The text from the link.</param>
    /// <returns><c>true</c> for 43 base64url characters.</returns>
    public static bool IsWellFormed(string? token) =>
        token is { Length: 43 } && token.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_');
}
