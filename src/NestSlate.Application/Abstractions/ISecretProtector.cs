namespace NestSlate.Application.Abstractions;

/// <summary>
/// Encrypts secrets (SMTP passwords, API keys, private calendar links) before they are stored, and decrypts them
/// only where they are used. Implemented with ASP.NET Core Data Protection; keys never live in the database.
/// </summary>
public interface ISecretProtector
{
    /// <summary>Encrypts a secret for storage.</summary>
    /// <param name="purpose">What the secret is for, for example <c>email.smtp</c>; a secret only decrypts with its own purpose.</param>
    /// <param name="secret">The secret in clear text.</param>
    /// <returns>The encrypted secret, safe to store.</returns>
    string Protect(string purpose, string secret);

    /// <summary>Decrypts a stored secret.</summary>
    /// <param name="purpose">The purpose given when the secret was protected.</param>
    /// <param name="protectedSecret">The stored, encrypted secret.</param>
    /// <returns>The secret in clear text.</returns>
    string Unprotect(string purpose, string protectedSecret);
}
