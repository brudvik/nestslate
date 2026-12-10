namespace NestSlate.Application.Platform;

/// <summary>Purposes for <see cref="Abstractions.ISecretProtector"/>. A secret only decrypts with the purpose it was stored with.</summary>
public static class SecretPurposes
{
    /// <summary>The SMTP password in <see cref="Domain.Platform.EmailSettings"/>.</summary>
    public const string SmtpPassword = "email.smtp.password";

    /// <summary>The MySQL password in the database settings file from first-run setup.</summary>
    public const string DatabasePassword = "database.password";

    /// <summary>A family's ICS link (private calendars are as good as passwords).</summary>
    public const string SourceUrl = "source.url";

    /// <summary>The site administrator's Min Renovasjon key from Norkart.</summary>
    public const string WasteKey = "source.waste.key";
}
