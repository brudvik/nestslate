using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Domain.Families;
using NestSlate.Domain.Invitations;

namespace NestSlate.Application.Invitations;

/// <summary>What the invitation page shows before someone accepts: never the family's content, only its name.</summary>
/// <param name="Purpose">Join a family, or become a family administrator.</param>
/// <param name="FamilyName">The family's name, for family invitations.</param>
/// <param name="InvitedBy">The inviter's name.</param>
/// <param name="Role">The role in the family.</param>
/// <param name="Email">The address it was sent to, if any (prefills the form).</param>
/// <param name="Problem">Why it cannot be used (<c>invitation.expired</c>, …), or <c>null</c>.</param>
public sealed record InvitationPreview(InvitationPurpose Purpose, string? FamilyName, string InvitedBy, FamilyRole Role, string? Email, string? Problem);

/// <summary>Looks up an invitation by the token in its link. Anyone with the link may ask.</summary>
/// <param name="Token">The token from the link.</param>
public sealed record GetInvitation(string Token) : IQuery<InvitationPreview?>;

/// <summary>Handles <see cref="GetInvitation"/>.</summary>
/// <param name="db">The model.</param>
/// <param name="people">The inviter's name.</param>
/// <param name="clock">The current time.</param>
internal sealed class GetInvitationHandler(INestSlateDb db, IPeopleDirectory people, IClock clock) : IQueryHandler<GetInvitation, InvitationPreview?>
{
    /// <inheritdoc />
    public async Task<InvitationPreview?> Handle(GetInvitation query, CancellationToken ct)
    {
        if (!InvitationToken.IsWellFormed(query.Token)) return null;
        var hash = InvitationToken.Hash(query.Token);
        var invitation = await db.Invitations.AsNoTracking().SingleOrDefaultAsync(i => i.TokenHash == hash, ct);
        if (invitation is null) return null;

        var familyName = invitation.FamilyId is { } familyId
            ? await db.Families.Where(f => f.Id == familyId).Select(f => f.Name).SingleOrDefaultAsync(ct)
            : null;
        var inviter = await people.FindAsync(invitation.CreatedBy, ct);
        return new InvitationPreview(invitation.Purpose, familyName, inviter?.DisplayName ?? "", invitation.Role, invitation.Email,
            invitation.Problem(clock.UtcNow));
    }
}
