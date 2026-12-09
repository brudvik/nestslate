using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Domain.Families;

namespace NestSlate.Application.Families;

/// <summary>
/// Loads a family with its members for someone who belongs to it. A family the actor is not a member of is reported
/// as not found, so nobody can probe which families exist.
/// </summary>
internal static class FamilyAccess
{
    /// <summary>The family, when the actor is a member.</summary>
    /// <param name="db">The write model.</param>
    /// <param name="familyId">The family.</param>
    /// <param name="actorId">Who is asking.</param>
    /// <param name="ct">Cancels the read.</param>
    /// <returns>The family with its members.</returns>
    /// <exception cref="NotFoundException"><c>family.not_found</c> when it does not exist or the actor is not a member.</exception>
    public static async Task<Family> ForMemberAsync(this INestSlateDb db, Guid familyId, Guid actorId, CancellationToken ct)
    {
        var family = await db.Families.Include(f => f.Members).SingleOrDefaultAsync(f => f.Id == familyId, ct);
        return family?.MemberFor(actorId) is not null ? family : throw new NotFoundException("family.not_found");
    }

    /// <summary>The family, when the actor is one of its administrators.</summary>
    /// <param name="db">The write model.</param>
    /// <param name="familyId">The family.</param>
    /// <param name="actorId">Who is asking.</param>
    /// <param name="ct">Cancels the read.</param>
    /// <returns>The family with its members.</returns>
    /// <exception cref="NotFoundException">Not a member.</exception>
    /// <exception cref="AccessDeniedException">A member, but not an administrator.</exception>
    public static async Task<Family> ForAdminAsync(this INestSlateDb db, Guid familyId, Guid actorId, CancellationToken ct)
    {
        var family = await db.ForMemberAsync(familyId, actorId, ct);
        return family.IsAdmin(actorId) ? family : throw new AccessDeniedException();
    }
}
