using NestSlate.Domain.Common;

namespace NestSlate.Domain.Devices;

/// <summary>
/// A display paired through NestSlate Connect. It reads one dashboard in one family with its own token, and has
/// no user account. Only the SHA-256 hash of the token is stored.
/// </summary>
public sealed class Device : AggregateRoot
{
    /// <summary>For EF Core materialisation only.</summary>
    private Device() { }

    /// <summary>Longest device name.</summary>
    public const int MaxNameLength = 80;

    /// <summary>Creates a device when a family member approves a pairing request.</summary>
    /// <param name="id">The device id (UUIDv7, chosen by the caller).</param>
    /// <param name="familyId">The family the display belongs to.</param>
    /// <param name="dashboardId">The dashboard the display shows; <c>null</c> until one is chosen in NestSlate Studio.</param>
    /// <param name="name">Name chosen by the member, for example «Gang 1. etg».</param>
    /// <param name="tokenHash">SHA-256 hash (32 bytes) of the device token; the token itself is never stored.</param>
    /// <param name="pairedBy">The member who approved the pairing.</param>
    /// <param name="nowUtc">The current time in UTC.</param>
    /// <exception cref="DomainException"><c>device.name_required</c> or <c>device.name_too_long</c>.</exception>
    public Device(Guid id, Guid familyId, Guid? dashboardId, string name, byte[] tokenHash, Guid pairedBy, DateTime nowUtc)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new DomainException("device.name_required");
        if (name.Trim().Length > MaxNameLength) throw new DomainException("device.name_too_long");
        if (tokenHash.Length != 32) throw new ArgumentException("Token hash must be SHA-256 (32 bytes).", nameof(tokenHash));
        Id = id;
        FamilyId = familyId;
        DashboardId = dashboardId;
        Name = name.Trim();
        TokenHash = tokenHash;
        PairedBy = pairedBy;
        PairedAtUtc = nowUtc;
        LastSeenUtc = nowUtc;
    }

    /// <summary>The family the display belongs to.</summary>
    public Guid FamilyId { get; private set; }

    /// <summary>The dashboard the display shows; <c>null</c> until one is chosen.</summary>
    public Guid? DashboardId { get; private set; }

    /// <summary>Name shown in the family's device list.</summary>
    public string Name { get; private set; } = "";

    /// <summary>SHA-256 hash of the device token, used to authenticate the display.</summary>
    public byte[] TokenHash { get; private set; } = [];

    /// <summary>The member who approved the pairing.</summary>
    public Guid PairedBy { get; private set; }

    /// <summary>When the device was paired, in UTC.</summary>
    public DateTime PairedAtUtc { get; private set; }

    /// <summary>Last time the display contacted the server, in UTC.</summary>
    public DateTime LastSeenUtc { get; private set; }

    /// <summary>When access was revoked, in UTC; <c>null</c> while the device is active.</summary>
    public DateTime? RevokedAtUtc { get; private set; }

    /// <summary>Who revoked access; set together with <see cref="RevokedAtUtc"/>.</summary>
    public Guid? RevokedBy { get; private set; }

    /// <summary>Whether the display may still read its dashboard.</summary>
    public bool IsActive => RevokedAtUtc is null;

    /// <summary>Revokes the device. Revoking twice is a no-op, so a retried command is safe.</summary>
    /// <param name="revokedBy">The member or administrator who revoked access.</param>
    /// <param name="nowUtc">The current time in UTC.</param>
    public void Revoke(Guid revokedBy, DateTime nowUtc)
    {
        if (!IsActive) return;
        RevokedAtUtc = nowUtc;
        RevokedBy = revokedBy;
        Raise(new DeviceRevoked(Id, FamilyId, nowUtc));
    }

    /// <summary>Chooses the board the display shows; <c>null</c> shows none.</summary>
    /// <param name="dashboardId">A board in the same family (the caller checks), or <c>null</c>.</param>
    public void Show(Guid? dashboardId) => DashboardId = dashboardId;

    /// <summary>Records that the display contacted the server.</summary>
    /// <param name="nowUtc">The current time in UTC.</param>
    public void MarkSeen(DateTime nowUtc) => LastSeenUtc = nowUtc;

    /// <summary>The display's own language (<c>nb</c> or <c>en</c>), or <c>null</c> to follow the family.</summary>
    public string? Locale { get; private set; }

    /// <summary>The display's own IANA time zone, or <c>null</c> to follow the family (a screen at the cabin abroad).</summary>
    public string? TimeZone { get; private set; }

    /// <summary>Renames the display and sets its own language and time zone.</summary>
    /// <param name="name">The new name.</param>
    /// <param name="locale"><c>nb</c>, <c>en</c>, or <c>null</c> for the family's.</param>
    /// <param name="timeZone">An IANA time zone such as <c>Europe/Oslo</c>, or <c>null</c> for the family's.</param>
    /// <exception cref="DomainException">
    /// <c>device.name_required</c>, <c>device.name_too_long</c>, <c>device.invalid_locale</c> or <c>device.invalid_time_zone</c>.
    /// </exception>
    public void Configure(string name, string? locale, string? timeZone)
    {
        var trimmed = (name ?? "").Trim();
        if (trimmed.Length == 0) throw new DomainException("device.name_required");
        if (trimmed.Length > MaxNameLength) throw new DomainException("device.name_too_long");
        var lang = string.IsNullOrWhiteSpace(locale) ? null : locale.Trim();
        if (lang is not (null or "nb" or "en")) throw new DomainException("device.invalid_locale");
        var zone = string.IsNullOrWhiteSpace(timeZone) ? null : timeZone.Trim();
        // IANA names only (they contain a slash, or are UTC), so browsers on the display understand them too.
        if (zone is not null && (zone.Length > 64 || !(zone.Contains('/') || zone == "UTC") || !TimeZoneInfo.TryFindSystemTimeZoneById(zone, out _)))
            throw new DomainException("device.invalid_time_zone");
        Name = trimmed;
        Locale = lang;
        TimeZone = zone;
    }
}
