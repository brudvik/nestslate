using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Domain.Families;

namespace NestSlate.Application.Families;

/// <summary>An open invitation as administrators see it (never the token).</summary>
/// <param name="Id">The invitation.</param>
/// <param name="Role">The role it gives.</param>
/// <param name="Email">The address it was e-mailed to, if any.</param>
/// <param name="CreatedAtUtc">When it was created.</param>
/// <param name="ExpiresAtUtc">When it stops working.</param>
public sealed record PendingInvitation(Guid Id, FamilyRole Role, string? Email, DateTime CreatedAtUtc, DateTime ExpiresAtUtc);

/// <summary>A family as one of its members sees it.</summary>
/// <param name="Id">The family.</param>
/// <param name="Name">Its name.</param>
/// <param name="MyRole">The asker's role.</param>
/// <param name="Members">The members.</param>
/// <param name="Invitations">Open invitations; only for administrators, otherwise empty.</param>
public sealed record FamilyDetails(Guid Id, string Name, FamilyRole MyRole, IReadOnlyList<MemberView> Members, IReadOnlyList<PendingInvitation> Invitations);

/// <summary>A family with its members, for one of its members.</summary>
/// <param name="FamilyId">The family.</param>
/// <param name="UserId">Who is asking; must be a member.</param>
public sealed record GetFamily(Guid FamilyId, Guid UserId) : IQuery<FamilyDetails>;

/// <summary>Handles <see cref="GetFamily"/>.</summary>
/// <param name="db">The model.</param>
/// <param name="people">Names of the members.</param>
/// <param name="clock">The current time, to leave out expired invitations.</param>
internal sealed class GetFamilyHandler(INestSlateDb db, IPeopleDirectory people, IClock clock) : IQueryHandler<GetFamily, FamilyDetails>
{
    /// <inheritdoc />
    public async Task<FamilyDetails> Handle(GetFamily query, CancellationToken ct)
    {
        var family = await db.ForMemberAsync(query.FamilyId, query.UserId, ct);
        var myRole = family.MemberFor(query.UserId)!.Role;
        var members = await people.FamilyMembersAsync(family.Id, ct);

        IReadOnlyList<PendingInvitation> invitations = [];
        if (myRole == FamilyRole.Admin)
        {
            var now = clock.UtcNow;
            invitations = await db.Invitations.AsNoTracking()
                .Where(i => i.FamilyId == family.Id && i.AcceptedAtUtc == null && i.RevokedAtUtc == null && i.ExpiresAtUtc > now)
                .OrderByDescending(i => i.CreatedAtUtc)
                .Select(i => new PendingInvitation(i.Id, i.Role, i.Email, i.CreatedAtUtc, i.ExpiresAtUtc))
                .ToListAsync(ct);
        }
        return new FamilyDetails(family.Id, family.Name, myRole, members, invitations);
    }
}
