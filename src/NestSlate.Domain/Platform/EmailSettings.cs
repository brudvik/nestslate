using NestSlate.Domain.Common;

namespace NestSlate.Domain.Platform;

/// <summary>
/// The platform's outgoing e-mail server, configured by the site administrator in NestSlate Admin.
/// There is at most one row. The password is stored encrypted; this type never sees it in clear text.
/// Until it exists, NestSlate sends no e-mail and sign-in by e-mail code is unavailable.
/// </summary>
public sealed class EmailSettings : AggregateRoot
{
    /// <summary>For EF Core materialisation only.</summary>
    private EmailSettings() { }

    /// <summary>Creates the settings the first time the site administrator saves them.</summary>
    /// <param name="updatedBy">The site administrator saving the settings.</param>
    /// <param name="nowUtc">The current time in UTC.</param>
    public EmailSettings(Guid updatedBy, DateTime nowUtc)
    {
        UpdatedBy = updatedBy;
        UpdatedAtUtc = nowUtc;
    }

    /// <summary>SMTP host name, for example <c>smtp.example.com</c>.</summary>
    public string Host { get; private set; } = "";

    /// <summary>SMTP port, for example 587.</summary>
    public int Port { get; private set; }

    /// <summary>How the connection is secured.</summary>
    public SmtpSecurity Security { get; private set; }

    /// <summary>User name for SMTP authentication; empty when the server needs none.</summary>
    public string UserName { get; private set; } = "";

    /// <summary>The SMTP password, encrypted with ASP.NET Core Data Protection; <c>null</c> when none is set.</summary>
    public string? PasswordProtected { get; private set; }

    /// <summary>Sender address, for example <c>noreply@nestslate.no</c>.</summary>
    public string FromAddress { get; private set; } = "";

    /// <summary>Sender name shown in mail clients, for example <c>NestSlate</c>.</summary>
    public string FromName { get; private set; } = "";

    /// <summary>The site administrator who last changed the settings.</summary>
    public Guid UpdatedBy { get; private set; }

    /// <summary>When the settings were last changed, in UTC.</summary>
    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>Replaces the server settings. The password is only changed when <paramref name="passwordProtected"/> is given.</summary>
    /// <param name="host">SMTP host name; must not be empty.</param>
    /// <param name="port">SMTP port, 1–65535.</param>
    /// <param name="security">How the connection is secured.</param>
    /// <param name="userName">User name, or empty.</param>
    /// <param name="passwordProtected">New encrypted password, or <c>null</c> to keep the current one.</param>
    /// <param name="fromAddress">Sender address; must not be empty.</param>
    /// <param name="fromName">Sender name; must not be empty.</param>
    /// <param name="updatedBy">The site administrator saving the settings.</param>
    /// <param name="nowUtc">The current time in UTC.</param>
    public void Update(string host, int port, SmtpSecurity security, string userName, string? passwordProtected,
        string fromAddress, string fromName, Guid updatedBy, DateTime nowUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(host);
        ArgumentException.ThrowIfNullOrWhiteSpace(fromAddress);
        ArgumentException.ThrowIfNullOrWhiteSpace(fromName);
        ArgumentOutOfRangeException.ThrowIfLessThan(port, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(port, 65535);
        Host = host.Trim();
        Port = port;
        Security = security;
        UserName = userName.Trim();
        if (passwordProtected is not null) PasswordProtected = passwordProtected;
        FromAddress = fromAddress.Trim();
        FromName = fromName.Trim();
        UpdatedBy = updatedBy;
        UpdatedAtUtc = nowUtc;
    }

    /// <summary>Removes the stored password, for a server that needs no authentication.</summary>
    public void ClearPassword() => PasswordProtected = null;
}
