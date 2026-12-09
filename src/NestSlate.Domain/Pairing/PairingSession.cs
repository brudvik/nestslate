using NestSlate.Domain.Common;

namespace NestSlate.Domain.Pairing;

/// <summary>
/// A display asking to be connected (NestSlate Connect). The display shows a short code and a QR code; a family member
/// who scans it and confirms the code approves the request. The code alone grants nothing: it only lets a signed-in
/// member find the request. The display already holds its future device token; approving turns that token's hash
/// into a <see cref="Devices.Device"/>, so the token never travels again.
/// </summary>
public sealed class PairingSession : AggregateRoot
{
    /// <summary>How long a code works. Short, because it is shown on a screen anyone in the room can see.</summary>
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(5);

    /// <summary>For EF Core materialisation only.</summary>
    private PairingSession() { }

    /// <summary>Starts a request.</summary>
    /// <param name="id">The session id (UUIDv7, chosen by the caller).</param>
    /// <param name="codeHash">SHA-256 (32 bytes) of the normalised pairing code.</param>
    /// <param name="tokenHash">SHA-256 (32 bytes) of the display's future device token.</param>
    /// <param name="deviceInfo">What the display says about itself (browser and platform), shown to the approver.</param>
    /// <param name="nowUtc">The current time in UTC.</param>
    public PairingSession(Guid id, byte[] codeHash, byte[] tokenHash, string deviceInfo, DateTime nowUtc)
    {
        if (codeHash.Length != 32 || tokenHash.Length != 32) throw new ArgumentException("Hashes must be SHA-256 (32 bytes).");
        Id = id;
        CodeHash = codeHash;
        TokenHash = tokenHash;
        var info = (deviceInfo ?? "").Trim();
        DeviceInfo = info.Length > 200 ? info[..200] : info;
        CreatedAtUtc = nowUtc;
        ExpiresAtUtc = nowUtc + Lifetime;
    }

    /// <summary>SHA-256 of the pairing code.</summary>
    public byte[] CodeHash { get; private set; } = [];

    /// <summary>SHA-256 of the device token the display holds.</summary>
    public byte[] TokenHash { get; private set; } = [];

    /// <summary>Browser and platform reported by the display, shown to the approver so a swapped QR code stands out.</summary>
    public string DeviceInfo { get; private set; } = "";

    /// <summary>When the request was made, in UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>When the code stops working, in UTC.</summary>
    public DateTime ExpiresAtUtc { get; private set; }

    /// <summary>When it was approved, in UTC; <c>null</c> while waiting.</summary>
    public DateTime? ApprovedAtUtc { get; private set; }

    /// <summary>Who approved it.</summary>
    public Guid? ApprovedBy { get; private set; }

    /// <summary>The device the approval created.</summary>
    public Guid? DeviceId { get; private set; }

    /// <summary>Why the request cannot be approved now, as an error code, or <c>null</c>.</summary>
    /// <param name="nowUtc">The current time in UTC.</param>
    /// <returns><c>pairing.used</c>, <c>pairing.expired</c> or <c>null</c>.</returns>
    public string? Problem(DateTime nowUtc) =>
        ApprovedAtUtc is not null ? "pairing.used" : nowUtc >= ExpiresAtUtc ? "pairing.expired" : null;

    /// <summary>Approves the request. Single use: a second approval fails.</summary>
    /// <param name="deviceId">The device created for the display.</param>
    /// <param name="approvedBy">The member who approved.</param>
    /// <param name="nowUtc">The current time in UTC.</param>
    /// <exception cref="DomainException">The request is used or expired.</exception>
    public void Approve(Guid deviceId, Guid approvedBy, DateTime nowUtc)
    {
        if (Problem(nowUtc) is { } problem) throw new DomainException(problem);
        ApprovedAtUtc = nowUtc;
        ApprovedBy = approvedBy;
        DeviceId = deviceId;
    }
}
