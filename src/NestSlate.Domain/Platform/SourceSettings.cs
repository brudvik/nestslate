using System.Text.RegularExpressions;
using NestSlate.Domain.Common;

namespace NestSlate.Domain.Platform;

/// <summary>
/// Platform-wide settings for fetching sources, set by the site administrator. MET Norway (Yr) and Entur require every
/// request to say who is behind it, so whoever runs a NestSlate installation answers for its traffic: weather is not
/// fetched until a MET contact is set, and transit not until an Entur client name is set. At most one row.
/// </summary>
public sealed partial class SourceSettings : AggregateRoot
{
    /// <summary>Longest contact.</summary>
    public const int MaxContactLength = 200;

    /// <summary>Longest Entur client name.</summary>
    public const int MaxClientNameLength = 100;

    /// <summary>Strømstøtte threshold for 2026, NOK per kWh without VAT, until the site administrator changes it.</summary>
    public const decimal DefaultSupportThresholdNok = 0.77m;

    /// <summary>Strømstøtte share above the threshold for 2026, in percent.</summary>
    public const int DefaultSupportPercent = 90;

    /// <summary>Norgespris for 2026, NOK per kWh without VAT.</summary>
    public const decimal DefaultNorgesprisNok = 0.40m;

    /// <summary>Highest price accepted for a threshold or Norgespris, NOK per kWh: anything above is a typo.</summary>
    public const decimal MaxRateNok = 10m;

    /// <summary>For EF Core materialisation only.</summary>
    private SourceSettings() { }

    /// <summary>Creates the settings the first time they are saved.</summary>
    /// <param name="metContact">E-mail or web address MET can reach the operator at, or <c>null</c>.</param>
    /// <param name="enturClientName">Entur client name (<c>company-application</c>), or <c>null</c>.</param>
    /// <param name="updatedBy">The site administrator.</param>
    /// <param name="nowUtc">The current time in UTC.</param>
    public SourceSettings(string? metContact, string? enturClientName, Guid updatedBy, DateTime nowUtc) =>
        Configure(metContact, enturClientName, updatedBy, nowUtc);

    /// <summary>Contact sent to MET in the User-Agent, or <c>null</c> while weather is off.</summary>
    public string? MetContact { get; private set; }

    /// <summary>Sent to Entur as <c>ET-Client-Name</c>, or <c>null</c> while transit is off.</summary>
    public string? EnturClientName { get; private set; }

    /// <summary>
    /// Strømstøtte: the state pays <see cref="SupportPercent"/> of the hourly price above this, NOK per kWh without VAT.
    /// The government sets it, usually yearly, so the site administrator keeps it current; screens use it for power
    /// widgets set to «after strømstøtte».
    /// </summary>
    public decimal SupportThresholdNok { get; private set; } = DefaultSupportThresholdNok;

    /// <summary>The share of the price above <see cref="SupportThresholdNok"/> the state pays, in percent.</summary>
    public int SupportPercent { get; private set; } = DefaultSupportPercent;

    /// <summary>Norgespris, the fixed price a household may choose instead, NOK per kWh without VAT.</summary>
    public decimal NorgesprisNok { get; private set; } = DefaultNorgesprisNok;

    /// <summary>Sets the rates for strømstøtte and Norgespris.</summary>
    /// <param name="supportThresholdNok">Threshold, NOK per kWh without VAT.</param>
    /// <param name="supportPercent">Share above the threshold, 0–100.</param>
    /// <param name="norgesprisNok">Norgespris, NOK per kWh without VAT.</param>
    /// <param name="updatedBy">The site administrator.</param>
    /// <param name="nowUtc">The current time in UTC.</param>
    /// <exception cref="DomainException"><c>sources.power_rates_invalid</c>.</exception>
    public void SetPowerRates(decimal supportThresholdNok, int supportPercent, decimal norgesprisNok, Guid updatedBy, DateTime nowUtc)
    {
        if (supportThresholdNok is < 0 or > MaxRateNok || supportPercent is < 0 or > 100 || norgesprisNok is < 0 or > MaxRateNok)
            throw new DomainException("sources.power_rates_invalid");
        SupportThresholdNok = decimal.Round(supportThresholdNok, 4);
        SupportPercent = supportPercent;
        NorgesprisNok = decimal.Round(norgesprisNok, 4);
        UpdatedBy = updatedBy;
        UpdatedAtUtc = nowUtc;
    }

    /// <summary>The longest Min Renovasjon key accepted.</summary>
    public const int MaxWasteKeyLength = 200;

    /// <summary>
    /// The Min Renovasjon key the site administrator got from Norkart, encrypted with <c>ISecretProtector</c>; <c>null</c>
    /// when not set, and then Min Renovasjon addresses cannot be added or fetched. NestSlate never ships a key of its own.
    /// </summary>
    public string? WasteKeyProtected { get; private set; }

    /// <summary>Sets or clears the Min Renovasjon key.</summary>
    /// <param name="protectedKey">The key, already encrypted; <c>null</c> to clear it.</param>
    /// <param name="updatedBy">The site administrator.</param>
    /// <param name="nowUtc">The current time.</param>
    public void SetWasteKey(string? protectedKey, Guid updatedBy, DateTime nowUtc)
    {
        WasteKeyProtected = protectedKey;
        UpdatedBy = updatedBy;
        UpdatedAtUtc = nowUtc;
    }

    /// <summary>The site administrator who last changed the settings.</summary>
    public Guid UpdatedBy { get; private set; }

    /// <summary>When the settings were last changed, in UTC.</summary>
    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>Changes the settings; an empty value turns that source off.</summary>
    /// <param name="metContact">E-mail or http(s) address, or empty.</param>
    /// <param name="enturClientName">For example <c>familienberg-nestslate</c>, or empty.</param>
    /// <param name="updatedBy">The site administrator.</param>
    /// <param name="nowUtc">The current time in UTC.</param>
    /// <exception cref="DomainException"><c>sources.contact_invalid</c> or <c>sources.client_name_invalid</c>.</exception>
    public void Configure(string? metContact, string? enturClientName, Guid updatedBy, DateTime nowUtc)
    {
        var contact = string.IsNullOrWhiteSpace(metContact) ? null : metContact.Trim();
        if (contact is not null && !IsValidContact(contact)) throw new DomainException("sources.contact_invalid");
        var client = string.IsNullOrWhiteSpace(enturClientName) ? null : enturClientName.Trim();
        if (client is not null && (client.Length > MaxClientNameLength || !ClientName().IsMatch(client)))
            throw new DomainException("sources.client_name_invalid");
        MetContact = contact;
        EnturClientName = client;
        UpdatedBy = updatedBy;
        UpdatedAtUtc = nowUtc;
    }

    private static bool IsValidContact(string contact)
    {
        var at = contact.IndexOf('@');
        var isEmail = at > 0 && at < contact.Length - 3 && !contact.Contains(' ');
        var isUrl = Uri.TryCreate(contact, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https";
        // Only characters that are safe inside a User-Agent header.
        var safe = contact.All(c => c is >= ' ' and <= '~' && c is not ('(' or ')' or ';'));
        return contact.Length <= MaxContactLength && (isEmail || isUrl) && safe;
    }

    /// <summary>Entur's format: company and application joined by a hyphen, plain characters only.</summary>
    [GeneratedRegex("^[A-Za-z0-9_.]+-[A-Za-z0-9_.-]+$")]
    private static partial Regex ClientName();
}
