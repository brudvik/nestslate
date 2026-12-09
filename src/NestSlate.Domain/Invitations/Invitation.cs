using NestSlate.Domain.Common;
using NestSlate.Domain.Families;

namespace NestSlate.Domain.Invitations;

/// <summary>
/// An invitation, shared as a link or QR code (and by e-mail when an e-mail server is configured). Only a hash of the
/// secret token is stored, so the database alone cannot be used to accept invitations. An invitation can be used once,
/// expires after <see cref="Lifetime"/> and can be revoked.
/// </summary>
public sealed class Invitation : AggregateRoot
{
    /// <summary>How long an invitation stays valid.</summary>
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(7);

    /// <summary>For EF Core materialisation only.</summary>
    private Invitation() { }

    /// <summary>Creates an invitation.</summary>
    /// <param name="id">The invitation's id, chosen by the caller (UUIDv7).</param>
    /// <param name="purpose">Join a family, or become a family administrator.</param>
    /// <param name="familyId">The family to join; required for <see cref="InvitationPurpose.FamilyMember"/>, else <c>null</c>.</param>
    /// <param name="role">The role in the family; ignored for family administrators.</param>
    /// <param name="tokenHash">SHA-256 of the secret token in the link (32 bytes).</param>
    /// <param name="email">The address it was sent to, or <c>null</c> for a link or QR code only.</param>
    /// <param name="createdBy">Who created it.</param>
    /// <param name="nowUtc">When it was created.</param>
    /// <exception cref="DomainException"><c>invitation.family_required</c>.</exception>
    public Invitation(Guid id, InvitationPurpose purpose, Guid? familyId, FamilyRole role, byte[] tokenHash, string? email, Guid createdBy, DateTime nowUtc)
    {
        if (purpose == InvitationPurpose.FamilyMember && familyId is null) throw new DomainException("invitation.family_required");
        if (tokenHash is not { Length: 32 }) throw new ArgumentException("A SHA-256 hash is 32 bytes.", nameof(tokenHash));
        Id = id;
        Purpose = purpose;
        FamilyId = purpose == InvitationPurpose.FamilyMember ? familyId : null;
        Role = purpose == InvitationPurpose.FamilyMember ? role : FamilyRole.Admin;
        TokenHash = tokenHash;
        Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim();
        CreatedBy = createdBy;
        CreatedAtUtc = nowUtc;
        ExpiresAtUtc = nowUtc + Lifetime;
    }

    /// <summary>What accepting gives.</summary>
    public InvitationPurpose Purpose { get; private set; }

    /// <summary>The family to join, for family invitations.</summary>
    public Guid? FamilyId { get; private set; }

    /// <summary>The role in the family.</summary>
    public FamilyRole Role { get; private set; }

    /// <summary>SHA-256 of the secret token.</summary>
    public byte[] TokenHash { get; private set; } = [];

    /// <summary>The address the invitation was e-mailed to, if any.</summary>
    public string? Email { get; private set; }

    /// <summary>Who created it.</summary>
    public Guid CreatedBy { get; private set; }

    /// <summary>When it was created, in UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>When it stops working, in UTC.</summary>
    public DateTime ExpiresAtUtc { get; private set; }

    /// <summary>When it was accepted, or <c>null</c>.</summary>
    public DateTime? AcceptedAtUtc { get; private set; }

    /// <summary>The account that accepted it, or <c>null</c>.</summary>
    public Guid? AcceptedBy { get; private set; }

    /// <summary>When it was revoked, or <c>null</c>.</summary>
    public DateTime? RevokedAtUtc { get; private set; }

    /// <summary>Why the invitation cannot be used now, or <c>null</c> when it can.</summary>
    /// <param name="nowUtc">The current time.</param>
    /// <returns><c>invitation.revoked</c>, <c>invitation.used</c>, <c>invitation.expired</c> or <c>null</c>.</returns>
    public string? Problem(DateTime nowUtc) =>
        RevokedAtUtc is not null ? "invitation.revoked"
        : AcceptedAtUtc is not null ? "invitation.used"
        : nowUtc >= ExpiresAtUtc ? "invitation.expired"
        : null;

    /// <summary>Marks the invitation as used by an account.</summary>
    /// <param name="userId">The account accepting it.</param>
    /// <param name="nowUtc">The current time.</param>
    /// <exception cref="DomainException">The invitation is revoked, used or expired.</exception>
    public void Accept(Guid userId, DateTime nowUtc)
    {
        if (Problem(nowUtc) is { } problem) throw new DomainException(problem);
        AcceptedAtUtc = nowUtc;
        AcceptedBy = userId;
    }

    /// <summary>Revokes the invitation; revoking twice changes nothing.</summary>
    /// <param name="nowUtc">The current time.</param>
    /// <exception cref="DomainException"><c>invitation.used</c> when it was already accepted.</exception>
    public void Revoke(DateTime nowUtc)
    {
        if (AcceptedAtUtc is not null) throw new DomainException("invitation.used");
        RevokedAtUtc ??= nowUtc;
    }
}
