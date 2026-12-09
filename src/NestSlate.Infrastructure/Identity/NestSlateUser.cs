using Microsoft.AspNetCore.Identity;

namespace NestSlate.Infrastructure.Identity;

/// <summary>
/// A NestSlate account (ASP.NET Core Identity). Accounts sign in with passkeys; when an e-mail server is configured
/// they can also use a one-time e-mail code. Accounts have no passwords.
/// </summary>
public sealed class NestSlateUser : IdentityUser<Guid>
{
    /// <summary>Creates an account with a time-ordered UUIDv7 id.</summary>
    public NestSlateUser() => Id = Guid.CreateVersion7();

    /// <summary>Name shown in the app, for example «Kari Berg».</summary>
    public string DisplayName { get; set; } = "";

    /// <summary>Preferred language: <c>nb</c> or <c>en</c>.</summary>
    public string Locale { get; set; } = "nb";

    /// <summary>When the account was created, in UTC.</summary>
    public DateTime CreatedAtUtc { get; set; }

    /// <summary>Last successful sign-in, in UTC; <c>null</c> before the first.</summary>
    public DateTime? LastSignInAtUtc { get; set; }

    /// <summary>SHA-256 hash of the pending one-time e-mail code; <c>null</c> when none is pending.</summary>
    public byte[]? SignInCodeHash { get; set; }

    /// <summary>When the pending e-mail code expires, in UTC.</summary>
    public DateTime? SignInCodeExpiresAtUtc { get; set; }

    /// <summary>Wrong guesses at the pending e-mail code; the code is discarded after five.</summary>
    public int SignInCodeAttempts { get; set; }
}
