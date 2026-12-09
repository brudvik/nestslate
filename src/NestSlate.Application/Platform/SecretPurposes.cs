namespace NestSlate.Application.Platform;

/// <summary>Purposes for <see cref="Abstractions.ISecretProtector"/>. A secret only decrypts with the purpose it was stored with.</summary>
public static class SecretPurposes
{
    /// <summary>The SMTP password in <see cref="Domain.Platform.EmailSettings"/>.</summary>
    public const string SmtpPassword = "email.smtp.password";

    /// <summary>The MySQL password in the database settings file from first-run setup.</summary>
    public const string DatabasePassword = "database.password";
}
