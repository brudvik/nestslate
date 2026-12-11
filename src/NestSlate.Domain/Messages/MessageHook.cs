using NestSlate.Domain.Common;

namespace NestSlate.Domain.Messages;

/// <summary>
/// A webhook that posts messages to a family's screens: a secret address that Homey flows, Home Assistant automations
/// or any script can call («The washing machine is done»). Only the SHA-256 of its token is stored; the token is shown
/// once, when made. Family administrators make and remove them.
/// </summary>
public sealed class MessageHook : AggregateRoot
{
    /// <summary>The longest name.</summary>
    public const int MaxNameLength = 40;

    /// <summary>The most webhooks a family has.</summary>
    public const int MaxPerFamily = 10;

    private MessageHook() { }

    /// <summary>Makes a webhook.</summary>
    /// <param name="id">Its id.</param>
    /// <param name="familyId">The family.</param>
    /// <param name="name">Shown as the author of its messages, such as «Homey».</param>
    /// <param name="tokenHash">SHA-256 of its token.</param>
    /// <param name="createdBy">The administrator.</param>
    /// <param name="nowUtc">The current time.</param>
    public MessageHook(Guid id, Guid familyId, string name, byte[] tokenHash, Guid createdBy, DateTime nowUtc)
    {
        var trimmed = (name ?? "").Trim();
        if (trimmed.Length == 0) throw new DomainException("hook.name_required");
        if (trimmed.Length > MaxNameLength) throw new DomainException("hook.name_too_long");
        if (tokenHash is not { Length: 32 }) throw new DomainException("hook.invalid_token");
        Id = id;
        FamilyId = familyId;
        Name = trimmed;
        TokenHash = tokenHash;
        CreatedBy = createdBy;
        CreatedAtUtc = nowUtc;
    }

    /// <summary>The family.</summary>
    public Guid FamilyId { get; private set; }

    /// <summary>The name.</summary>
    public string Name { get; private set; } = "";

    /// <summary>SHA-256 of the token.</summary>
    public byte[] TokenHash { get; private set; } = [];

    /// <summary>Who made it; its messages count as theirs for deleting.</summary>
    public Guid CreatedBy { get; private set; }

    /// <summary>When it was made (UTC).</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>When it last posted (UTC), so unused ones can be found and removed.</summary>
    public DateTime? LastUsedAtUtc { get; private set; }

    /// <summary>Notes a use.</summary>
    /// <param name="nowUtc">The current time.</param>
    public void Used(DateTime nowUtc) => LastUsedAtUtc = nowUtc;
}
