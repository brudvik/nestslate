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
        TokenIssuedAtUtc = nowUtc;
    }

    /// <summary>How long a device token is used before the display is given a new one.</summary>
    public static readonly TimeSpan TokenLifetime = TimeSpan.FromDays(30);

    /// <summary>When the current token was issued, in UTC.</summary>
    public DateTime TokenIssuedAtUtc { get; private set; }

    /// <summary>
    /// SHA-256 hash of a new token handed to the display but not yet used. Until the display uses it, the old token
    /// keeps working, so a reply lost on the way never locks a screen out; the first call with the new one retires the
    /// old.
    /// </summary>
    public byte[]? PendingTokenHash { get; private set; }

    /// <summary>Whether the token is old enough to be replaced.</summary>
    /// <param name="nowUtc">The current time in UTC.</param>
    /// <returns><c>true</c> when the display should fetch a new token.</returns>
    public bool TokenDue(DateTime nowUtc) => IsActive && nowUtc - TokenIssuedAtUtc >= TokenLifetime;

    /// <summary>Hands the display a new token; it replaces any earlier one not yet used.</summary>
    /// <param name="tokenHash">SHA-256 hash (32 bytes) of the new token.</param>
    public void OfferToken(byte[] tokenHash)
    {
        if (tokenHash.Length != 32) throw new ArgumentException("Token hash must be SHA-256 (32 bytes).", nameof(tokenHash));
        PendingTokenHash = tokenHash;
    }

    /// <summary>
    /// Records that the display called with a token: when it is the new one, it becomes the token and the old one stops
    /// working.
    /// </summary>
    /// <param name="tokenHash">SHA-256 hash of the token the display used.</param>
    /// <param name="nowUtc">The current time in UTC.</param>
    /// <returns><c>true</c> when the new token was taken into use.</returns>
    public bool UseToken(byte[] tokenHash, DateTime nowUtc)
    {
        if (PendingTokenHash is null || !PendingTokenHash.AsSpan().SequenceEqual(tokenHash)) return false;
        TokenHash = PendingTokenHash;
        PendingTokenHash = null;
        TokenIssuedAtUtc = nowUtc;
        return true;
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
        PendingTokenHash = null;
        Raise(new DeviceRevoked(Id, FamilyId, nowUtc));
    }

    /// <summary>Chooses the board the display shows; <c>null</c> shows none and ends any rotation.</summary>
    /// <param name="dashboardId">A board in the same family (the caller checks), or <c>null</c>.</param>
    public void Show(Guid? dashboardId)
    {
        DashboardId = dashboardId;
        Rotation = dashboardId is null ? [] : [.. Rotation.Where(id => id != dashboardId)];
    }

    /// <summary>At most this many boards take turns after the main one (five in all).</summary>
    public const int MaxRotation = 4;

    /// <summary>The shortest time a board stays on screen in a rotation.</summary>
    public const int MinRotationSeconds = 10;

    /// <summary>The longest time a board stays on screen in a rotation (an hour).</summary>
    public const int MaxRotationSeconds = 3600;

    /// <summary>The time each board stays on screen when none is chosen.</summary>
    public const int DefaultRotationSeconds = 60;

    /// <summary>
    /// Boards that take turns with the main board (<see cref="DashboardId"/>), in order; empty shows the main board only.
    /// Every screen in a rotation changes on the same clock, so screens side by side stay in step.
    /// </summary>
    public IReadOnlyList<Guid> Rotation { get; private set; } = [];

    /// <summary>How long each board in the rotation stays on screen.</summary>
    public int RotationSeconds { get; private set; } = DefaultRotationSeconds;

    /// <summary>Sets the boards that take turns with the main board.</summary>
    /// <param name="boards">Boards in the same family (the caller checks); the main board and repeats are left out.</param>
    /// <param name="seconds">How long each board stays on screen.</param>
    /// <exception cref="DomainException">
    /// <c>device.rotation_needs_board</c> without a main board, <c>device.rotation_too_long</c> or
    /// <c>device.rotation_interval_invalid</c>.
    /// </exception>
    public void SetRotation(IEnumerable<Guid> boards, int seconds)
    {
        var others = boards.Where(id => id != DashboardId).Distinct().ToList();
        if (others.Count > 0 && DashboardId is null) throw new DomainException("device.rotation_needs_board");
        if (others.Count > MaxRotation) throw new DomainException("device.rotation_too_long");
        if (seconds is < MinRotationSeconds or > MaxRotationSeconds) throw new DomainException("device.rotation_interval_invalid");
        Rotation = others;
        RotationSeconds = seconds;
    }

    /// <summary>Whether the display shows a board, alone or in its rotation.</summary>
    /// <param name="dashboardId">The board.</param>
    /// <returns><c>true</c> when it is the main board or in the rotation.</returns>
    public bool Shows(Guid dashboardId) => DashboardId == dashboardId || Rotation.Contains(dashboardId);

    /// <summary>Forgets a deleted board: the next board in the rotation becomes the main one.</summary>
    /// <param name="dashboardId">The deleted board.</param>
    public void Forget(Guid dashboardId)
    {
        var left = Rotation.Where(id => id != dashboardId).ToList();
        if (DashboardId == dashboardId)
        {
            DashboardId = left.Count > 0 ? left[0] : null;
            left = [.. left.Skip(1)];
        }
        Rotation = left;
    }

    /// <summary>Records that the display contacted the server.</summary>
    /// <param name="nowUtc">The current time in UTC.</param>
    public void MarkSeen(DateTime nowUtc) => LastSeenUtc = nowUtc;

    /// <summary>The display's own language (<c>nb</c> or <c>en</c>), or <c>null</c> to follow the family.</summary>
    public string? Locale { get; private set; }

    /// <summary>The display's own IANA time zone, or <c>null</c> to follow the family (a screen at the cabin abroad).</summary>
    public string? TimeZone { get; private set; }

    /// <summary>
    /// Whether the display stands where guests see it (a hallway, a living room): widgets marked private in Studio are
    /// then left out, data included.
    /// </summary>
    public bool SharedSpace { get; private set; }

    /// <summary>Marks the display as standing in a shared space, or not.</summary>
    /// <param name="shared">Whether guests can see it.</param>
    public void PlaceInSharedSpace(bool shared) => SharedSpace = shared;

    /// <summary>
    /// Whether people at the display may switch things on and off in the family's smart home from it. Off unless a family
    /// administrator turns it on; even then only on/off switches, never locks or alarms.
    /// </summary>
    public bool AllowControl { get; private set; }

    /// <summary>Lets the display switch things in the smart home, or not.</summary>
    /// <param name="allow">Whether it may.</param>
    public void AllowSmartHomeControl(bool allow) => AllowControl = allow;

    /// <summary>What the display does at night.</summary>
    public NightMode Night { get; private set; }

    /// <summary>When night starts, in minutes after midnight in the display's time zone.</summary>
    public int NightStartMinute { get; private set; } = 22 * 60;

    /// <summary>When night ends, in minutes after midnight; earlier than the start when night runs past midnight.</summary>
    public int NightEndMinute { get; private set; } = 6 * 60;

    /// <summary>Sets what the display does at night and when night is.</summary>
    /// <param name="mode">Off, dim or clock only.</param>
    /// <param name="startMinute">Start, minutes after midnight (0–1439).</param>
    /// <param name="endMinute">End, minutes after midnight (0–1439).</param>
    /// <exception cref="DomainException"><c>device.invalid_night</c>.</exception>
    public void SetNight(NightMode mode, int startMinute, int endMinute)
    {
        const int day = 24 * 60;
        if (!Enum.IsDefined(mode) || startMinute is < 0 or >= day || endMinute is < 0 or >= day
            || (mode != NightMode.Off && startMinute == endMinute))
            throw new DomainException("device.invalid_night");
        Night = mode;
        NightStartMinute = startMinute;
        NightEndMinute = endMinute;
    }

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
