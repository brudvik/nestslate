using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Domain.Invitations;

namespace NestSlate.Application.Invitations;

/// <summary>An open invitation to become a family administrator.</summary>
/// <param name="Id">The invitation.</param>
/// <param name="Email">The address it was e-mailed to, if any.</param>
/// <param name="CreatedAtUtc">When it was created.</param>
/// <param name="ExpiresAtUtc">When it stops working.</param>
public sealed record PendingAdministratorInvitation(Guid Id, string? Email, DateTime CreatedAtUtc, DateTime ExpiresAtUtc);

/// <summary>NestSlate Admin's overview: the family administrators and open invitations. Never family content.</summary>
/// <param name="Administrators">The family administrators.</param>
/// <param name="Invitations">Open invitations.</param>
public sealed record FamilyAdministratorOverview(IReadOnlyList<Person> Administrators, IReadOnlyList<PendingAdministratorInvitation> Invitations);

/// <summary>Lists family administrators and open invitations for the site administrator (checked by the API).</summary>
public sealed record ListFamilyAdministrators : IQuery<FamilyAdministratorOverview>;

/// <summary>Handles <see cref="ListFamilyAdministrators"/>.</summary>
/// <param name="db">The model.</param>
/// <param name="people">The administrators' names.</param>
/// <param name="clock">The current time.</param>
internal sealed class ListFamilyAdministratorsHandler(INestSlateDb db, IPeopleDirectory people, IClock clock)
    : IQueryHandler<ListFamilyAdministrators, FamilyAdministratorOverview>
{
    /// <inheritdoc />
    public async Task<FamilyAdministratorOverview> Handle(ListFamilyAdministrators query, CancellationToken ct)
    {
        var now = clock.UtcNow;
        var invitations = await db.Invitations.AsNoTracking()
            .Where(i => i.Purpose == InvitationPurpose.FamilyAdministrator && i.AcceptedAtUtc == null && i.RevokedAtUtc == null && i.ExpiresAtUtc > now)
            .OrderByDescending(i => i.CreatedAtUtc)
            .Select(i => new PendingAdministratorInvitation(i.Id, i.Email, i.CreatedAtUtc, i.ExpiresAtUtc))
            .ToListAsync(ct);
        return new FamilyAdministratorOverview(await people.FamilyAdministratorsAsync(ct), invitations);
    }
}
