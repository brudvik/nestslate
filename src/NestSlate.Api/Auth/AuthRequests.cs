using System.Text.Json;

namespace NestSlate.Api.Auth;

/// <summary>Asks for a one-time sign-in code by e-mail.</summary>
/// <param name="Email">The account's e-mail address.</param>
public sealed record EmailCodeRequest(string Email);

/// <summary>Signs in with a one-time e-mail code.</summary>
/// <param name="Email">The account's e-mail address.</param>
/// <param name="Code">The six-digit code from the e-mail.</param>
public sealed record EmailCodeVerifyRequest(string Email, string Code);

/// <summary>A WebAuthn credential from the browser (<c>PublicKeyCredential.toJSON()</c>).</summary>
/// <param name="Credential">The credential as JSON, passed to Identity unchanged.</param>
/// <param name="Name">Optional name for a new passkey, for example «iPhone».</param>
public sealed record CredentialRequest(JsonElement Credential, string? Name = null);

/// <summary>What the sign-in page may offer.</summary>
/// <param name="SetupOpen">First-run setup is open: no site administrator exists yet.</param>
/// <param name="EmailCodes">An e-mail server is configured, so sign-in by e-mail code is offered.</param>
public sealed record AuthOptionsResponse(bool SetupOpen, bool EmailCodes);

/// <summary>The signed-in account.</summary>
/// <param name="Id">Account id.</param>
/// <param name="Email">E-mail address.</param>
/// <param name="DisplayName">Name shown in the app.</param>
/// <param name="Locale">Preferred language.</param>
/// <param name="Roles">Platform roles.</param>
/// <param name="Method">How this session signed in: <c>passkey</c> or <c>email-code</c>.</param>
/// <param name="Passkeys">Number of registered passkeys.</param>
public sealed record MeResponse(Guid Id, string Email, string DisplayName, string Locale, IReadOnlyList<string> Roles,
    string? Method, int Passkeys);

/// <summary>A registered passkey.</summary>
/// <param name="Id">Credential id, base64url.</param>
/// <param name="Name">Name given when it was added.</param>
/// <param name="CreatedAt">When it was added.</param>
public sealed record PasskeyResponse(string Id, string? Name, DateTimeOffset CreatedAt);
