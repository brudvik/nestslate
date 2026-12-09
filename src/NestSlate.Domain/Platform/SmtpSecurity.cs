namespace NestSlate.Domain.Platform;

/// <summary>How the connection to the SMTP server is secured.</summary>
public enum SmtpSecurity
{
    /// <summary>No encryption. Only for a local test server such as Mailpit.</summary>
    None = 0,

    /// <summary>Plain connection upgraded with STARTTLS, usually port 587.</summary>
    StartTls = 1,

    /// <summary>TLS from the first byte, usually port 465.</summary>
    SslOnConnect = 2,
}
