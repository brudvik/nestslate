using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Domain.Common;
using NestSlate.Domain.Invitations;

namespace NestSlate.Application.Invitations;

/// <summary>
/// Uses an invitation for an account: marks it used and, for a family invitation, adds the membership. For a family
/// administrator invitation the API also gives the account the FamilyAdmin role, in the same transaction.
/// </summary>
/// <param name="Token">The token from the link.</param>
/// <param name="UserId">The account accepting it (new or signed in).</param>
public sealed record AcceptInvitation(string Token, Guid UserId) : ICommand;

/// <summary>Handles <see cref="AcceptInvitation"/>.</summary>
/// <param name="db">The write model.</param>
/// <param name="clock">The current time.</param>
internal sealed class AcceptInvitationHandler(INestSlateDb db, IClock clock) : ICommandHandler<AcceptInvitation>
{
    /// <inheritdoc />
    public async Task Handle(AcceptInvitation command, CancellationToken ct)
    {
        if (!InvitationToken.IsWellFormed(command.Token)) throw new NotFoundException("invitation.not_found");
        var hash = InvitationToken.Hash(command.Token);
        var invitation = await db.Invitations.SingleOrDefaultAsync(i => i.TokenHash == hash, ct)
            ?? throw new NotFoundException("invitation.not_found");

        var now = clock.UtcNow;
        invitation.Accept(command.UserId, now);
        if (invitation.Purpose == InvitationPurpose.FamilyMember)
        {
            var family = await db.Families.Include(f => f.Members).SingleOrDefaultAsync(f => f.Id == invitation.FamilyId, ct)
                ?? throw new DomainException("invitation.family_gone");
            family.AddMember(command.UserId, invitation.Role, now);
        }
        await db.SaveChangesAsync(ct);
    }
}
