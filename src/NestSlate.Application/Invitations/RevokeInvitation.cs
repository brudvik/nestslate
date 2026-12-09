using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Families;

namespace NestSlate.Application.Invitations;

/// <summary>
/// Revokes an open invitation so its link stops working. Family invitations: the family's administrators. Family
/// administrator invitations: the site administrator, which the API states with <paramref name="AsSiteAdmin"/>.
/// </summary>
/// <param name="InvitationId">The invitation.</param>
/// <param name="ActorId">Who is revoking.</param>
/// <param name="AsSiteAdmin">The API has checked that the actor is the site administrator.</param>
public sealed record RevokeInvitation(Guid InvitationId, Guid ActorId, bool AsSiteAdmin) : ICommand;

/// <summary>Handles <see cref="RevokeInvitation"/>.</summary>
/// <param name="db">The write model.</param>
/// <param name="clock">The current time.</param>
internal sealed class RevokeInvitationHandler(INestSlateDb db, IClock clock) : ICommandHandler<RevokeInvitation>
{
    /// <inheritdoc />
    public async Task Handle(RevokeInvitation command, CancellationToken ct)
    {
        var invitation = await db.Invitations.SingleOrDefaultAsync(i => i.Id == command.InvitationId, ct)
            ?? throw new NotFoundException("invitation.not_found");
        if (invitation.FamilyId is { } familyId) await db.ForAdminAsync(familyId, command.ActorId, ct);
        else if (!command.AsSiteAdmin) throw new NotFoundException("invitation.not_found");

        invitation.Revoke(clock.UtcNow);
        await db.SaveChangesAsync(ct);
    }
}
