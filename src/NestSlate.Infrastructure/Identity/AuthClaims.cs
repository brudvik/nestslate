namespace NestSlate.Infrastructure.Identity;

/// <summary>Claims NestSlate adds to the session cookie.</summary>
public static class AuthClaims
{
    /// <summary>How the session was authenticated (RFC 8176 «amr»): <see cref="Passkey"/> or <see cref="EmailCode"/>.</summary>
    public const string Method = "amr";

    /// <summary>Signed in with a passkey. Required for the site administrator.</summary>
    public const string Passkey = "passkey";

    /// <summary>Signed in with a one-time e-mail code.</summary>
    public const string EmailCode = "email-code";

    /// <summary>Authorization policy: site administrator signed in with a passkey.</summary>
    public const string SiteAdminPolicy = "SiteAdmin";

    /// <summary>Authorization policy: family administrators, who may create families.</summary>
    public const string FamilyAdminPolicy = "FamilyAdmin";
}
