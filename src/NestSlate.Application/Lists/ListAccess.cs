using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Families;
using NestSlate.Domain.Families;
using NestSlate.Domain.Lists;

namespace NestSlate.Application.Lists;

/// <summary>Loads a family's list with its items, for someone in the family.</summary>
internal static class ListAccess
{
    /// <summary>The list and its family, when the actor is a member and the list is the family's.</summary>
    /// <param name="db">The write model.</param>
    /// <param name="familyId">The family.</param>
    /// <param name="listId">The list.</param>
    /// <param name="actorId">Who asks.</param>
    /// <param name="ct">Cancels the read.</param>
    /// <returns>The family and the list with its items.</returns>
    /// <exception cref="NotFoundException"><c>family.not_found</c> or <c>list.not_found</c>.</exception>
    public static async Task<(Family Family, FamilyList List)> ListForMemberAsync(this INestSlateDb db, Guid familyId, Guid listId, Guid actorId,
        CancellationToken ct)
    {
        var family = await db.ForMemberAsync(familyId, actorId, ct);
        var list = await db.FamilyLists.Include(l => l.Items).SingleOrDefaultAsync(l => l.Id == listId && l.FamilyId == familyId, ct)
            ?? throw new NotFoundException("list.not_found");
        return (family, list);
    }
}
