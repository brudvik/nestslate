using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Families;
using NestSlate.Domain.Occasions;

namespace NestSlate.Application.Occasions;

/// <summary>The family's birthdays and countdowns, for a member, in calendar order.</summary>
/// <param name="FamilyId">The family.</param>
/// <param name="ActorId">Who asks.</param>
public sealed record ListOccasions(Guid FamilyId, Guid ActorId) : IQuery<IReadOnlyList<OccasionView>>;

/// <summary>An occasion as the portal and screens see it.</summary>
/// <param name="Id">The occasion.</param>
/// <param name="Kind">Birthday or countdown.</param>
/// <param name="Name">Whose birthday, or what is coming.</param>
/// <param name="Month">Month, 1–12.</param>
/// <param name="Day">Day of the month.</param>
/// <param name="Year">Birth year or the countdown's year.</param>
public sealed record OccasionView(Guid Id, OccasionKind Kind, string Name, int Month, int Day, int? Year);

/// <summary>Handles <see cref="ListOccasions"/>.</summary>
/// <param name="db">The write model.</param>
internal sealed class ListOccasionsHandler(INestSlateDb db) : IQueryHandler<ListOccasions, IReadOnlyList<OccasionView>>
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<OccasionView>> Handle(ListOccasions query, CancellationToken ct)
    {
        await db.ForMemberAsync(query.FamilyId, query.ActorId, ct);
        return await ListAsync(db, query.FamilyId, ct);
    }

    /// <summary>The family's occasions, without an access check: for screens, which are checked by their token.</summary>
    /// <param name="db">The write model.</param>
    /// <param name="familyId">The family.</param>
    /// <param name="ct">Cancels the read.</param>
    /// <returns>The occasions in calendar order.</returns>
    internal static async Task<IReadOnlyList<OccasionView>> ListAsync(INestSlateDb db, Guid familyId, CancellationToken ct) =>
        await db.Occasions.AsNoTracking().Where(o => o.FamilyId == familyId).OrderBy(o => o.Month).ThenBy(o => o.Day).ThenBy(o => o.Name)
            .Select(o => new OccasionView(o.Id, o.Kind, o.Name, o.Month, o.Day, o.Year)).ToListAsync(ct);
}
