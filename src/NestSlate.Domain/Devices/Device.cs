using NestSlate.Domain.Common;

namespace NestSlate.Domain.Devices;

/// <summary>A display paired through NestSlate Connect. It reads one dashboard in one family with its own token.</summary>
public sealed class Device : AggregateRoot
{
    private Device() { }

    public Device(Guid familyId, Guid dashboardId, string name, byte[] tokenHash, Guid pairedBy, DateTime nowUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (tokenHash.Length != 32) throw new ArgumentException("Token hash must be SHA-256 (32 bytes).", nameof(tokenHash));
        FamilyId = familyId;
        DashboardId = dashboardId;
        Name = name.Trim();
        TokenHash = tokenHash;
        PairedBy = pairedBy;
        PairedAtUtc = nowUtc;
        LastSeenUtc = nowUtc;
    }

    public Guid FamilyId { get; private set; }
    public Guid DashboardId { get; private set; }
    public string Name { get; private set; } = "";
    public byte[] TokenHash { get; private set; } = [];
    public Guid PairedBy { get; private set; }
    public DateTime PairedAtUtc { get; private set; }
    public DateTime LastSeenUtc { get; private set; }
    public DateTime? RevokedAtUtc { get; private set; }
    public Guid? RevokedBy { get; private set; }

    public bool IsActive => RevokedAtUtc is null;

    /// <summary>Revokes the device. Revoking twice is a no-op, so a retried command is safe.</summary>
    public void Revoke(Guid revokedBy, DateTime nowUtc)
    {
        if (!IsActive) return;
        RevokedAtUtc = nowUtc;
        RevokedBy = revokedBy;
        Raise(new DeviceRevoked(Id, FamilyId, nowUtc));
    }

    public void MarkSeen(DateTime nowUtc) => LastSeenUtc = nowUtc;
}

public sealed record DeviceRevoked(Guid DeviceId, Guid FamilyId, DateTime OccurredAtUtc) : IDomainEvent;
