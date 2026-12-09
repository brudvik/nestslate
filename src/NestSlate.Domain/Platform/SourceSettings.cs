using NestSlate.Domain.Common;

namespace NestSlate.Domain.Platform;

/// <summary>
/// Platform-wide settings for fetching sources, set by the site administrator. MET Norway (Yr) requires every request
/// to identify the application and a contact, so whoever runs a NestSlate installation answers for its traffic:
/// weather is not fetched until a contact is set. At most one row.
/// </summary>
public sealed class SourceSettings : AggregateRoot
{
    /// <summary>Longest contact.</summary>
    public const int MaxContactLength = 200;

    /// <summary>For EF Core materialisation only.</summary>
    private SourceSettings() { }

    /// <summary>Creates the settings the first time they are saved.</summary>
    /// <param name="metContact">E-mail address or web address MET can reach the operator at.</param>
    /// <param name="updatedBy">The site administrator.</param>
    /// <param name="nowUtc">The current time in UTC.</param>
    public SourceSettings(string metContact, Guid updatedBy, DateTime nowUtc) => Configure(metContact, updatedBy, nowUtc);

    /// <summary>Contact sent to MET in the User-Agent: an e-mail address or an http(s) address.</summary>
    public string MetContact { get; private set; } = "";

    /// <summary>The site administrator who last changed the settings.</summary>
    public Guid UpdatedBy { get; private set; }

    /// <summary>When the settings were last changed, in UTC.</summary>
    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>Changes the MET contact.</summary>
    /// <param name="metContact">E-mail address or http(s) address.</param>
    /// <param name="updatedBy">The site administrator.</param>
    /// <param name="nowUtc">The current time in UTC.</param>
    /// <exception cref="DomainException"><c>sources.contact_invalid</c>.</exception>
    public void Configure(string metContact, Guid updatedBy, DateTime nowUtc)
    {
        var contact = (metContact ?? "").Trim();
        var isEmail = contact.Contains('@') && !contact.Contains(' ') && contact.IndexOf('@') > 0 && contact.IndexOf('@') < contact.Length - 3;
        var isUrl = Uri.TryCreate(contact, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https";
        // Only characters that are safe inside a User-Agent header.
        var safe = contact.All(c => c is >= ' ' and <= '~' && c is not ('(' or ')' or ';'));
        if (contact.Length is 0 or > MaxContactLength || !(isEmail || isUrl) || !safe) throw new DomainException("sources.contact_invalid");
        MetContact = contact;
        UpdatedBy = updatedBy;
        UpdatedAtUtc = nowUtc;
    }
}
