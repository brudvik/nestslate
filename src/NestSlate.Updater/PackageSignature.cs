using System.Reflection;
using System.Security.Cryptography;

namespace NestSlate.Updater;

/// <summary>
/// Checks that a release package was signed with NestSlate's release key (ECDSA P-256 over SHA-256). The public key is
/// built into the updater, so neither a changed GitHub release nor a man in the middle can make it install other code.
/// The private key never leaves the owner's machine (<c>build/new-release-key.ps1</c>).
/// </summary>
/// <param name="publicKeyPem">The public key in PEM, or <c>null</c> when this build has none (then nothing is installed).</param>
public sealed class PackageSignature(string? publicKeyPem)
{
    /// <summary>The key built into this updater, if any.</summary>
    /// <returns>The checker.</returns>
    public static PackageSignature BuiltIn()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("release-key.pem");
        return new PackageSignature(stream is null ? null : new StreamReader(stream).ReadToEnd());
    }

    /// <summary>Whether this updater has a key to check with.</summary>
    public bool HasKey => !string.IsNullOrWhiteSpace(publicKeyPem);

    /// <summary>Checks a package against its signature.</summary>
    /// <param name="packagePath">The downloaded zip.</param>
    /// <param name="signature">The signature (DER, as <c>build/package.ps1</c> writes it).</param>
    /// <returns><c>true</c> only for a package signed with the release key.</returns>
    public bool IsValid(string packagePath, byte[] signature)
    {
        if (!HasKey) return false;
        try
        {
            using var key = ECDsa.Create();
            key.ImportFromPem(publicKeyPem);
            using var file = File.OpenRead(packagePath);
            var hash = SHA256.HashData(file);
            return key.VerifyHash(hash, signature, DSASignatureFormat.Rfc3279DerSequence);
        }
        catch (CryptographicException)
        {
            return false;
        }
    }
}
