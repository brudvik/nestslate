using System.Security.Cryptography;
using System.Text;

namespace NestSlate.Infrastructure.Identity;

/// <summary>
/// One-time six-digit e-mail codes. The code is random, stored only as a SHA-256 hash, valid for ten minutes,
/// discarded after five wrong guesses and cleared when used, so it works exactly once.
/// </summary>
internal static class SignInCodes
{
    /// <summary>How long a code is valid.</summary>
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);

    /// <summary>Wrong guesses allowed before the code is discarded.</summary>
    public const int MaxAttempts = 5;

    /// <summary>Creates a new code for the user, replacing any pending one.</summary>
    /// <param name="user">The account signing in.</param>
    /// <param name="nowUtc">The current time in UTC.</param>
    /// <returns>The code to send by e-mail, for example <c>048213</c>.</returns>
    public static string Issue(NestSlateUser user, DateTime nowUtc)
    {
        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6", System.Globalization.CultureInfo.InvariantCulture);
        user.SignInCodeHash = Hash(code);
        user.SignInCodeExpiresAtUtc = nowUtc + Lifetime;
        user.SignInCodeAttempts = 0;
        return code;
    }

    /// <summary>Checks a code and updates the attempt counter. A correct code is consumed.</summary>
    /// <param name="user">The account signing in.</param>
    /// <param name="code">The code the person typed; spaces are ignored.</param>
    /// <param name="nowUtc">The current time in UTC.</param>
    /// <returns><c>true</c> when the code was correct and still valid.</returns>
    public static bool Verify(NestSlateUser user, string code, DateTime nowUtc)
    {
        if (user.SignInCodeHash is null || user.SignInCodeExpiresAtUtc is not { } expires || expires < nowUtc)
        {
            Clear(user);
            return false;
        }

        var ok = CryptographicOperations.FixedTimeEquals(user.SignInCodeHash, Hash(code.Replace(" ", "", StringComparison.Ordinal)));
        if (ok || ++user.SignInCodeAttempts >= MaxAttempts) Clear(user);
        return ok;
    }

    private static void Clear(NestSlateUser user)
    {
        user.SignInCodeHash = null;
        user.SignInCodeExpiresAtUtc = null;
        user.SignInCodeAttempts = 0;
    }

    private static byte[] Hash(string code) => SHA256.HashData(Encoding.UTF8.GetBytes(code));
}
