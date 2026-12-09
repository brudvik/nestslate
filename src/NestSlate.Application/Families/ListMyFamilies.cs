using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Domain.Families;

namespace NestSlate.Application.Families;

/// <summary>A family in the list of the families someone belongs to.</summary>
/// <param name="Id">The family.</param>
/// <param name="Name">Its name.</param>
/// <param name="Role">The asker's role in it.</param>
/// <param name="MemberCount">How many members it has.</param>
public sealed record FamilySummary(Guid Id, string Name, FamilyRole Role, int MemberCount);

/// <summary>The families an account belongs to, by name.</summary>
/// <param name="UserId">The account.</param>
public sealed record ListMyFamilies(Guid UserId) : IQuery<IReadOnlyList<FamilySummary>>;

/// <summary>Handles <see cref="ListMyFamilies"/>.</summary>
/// <param name="db">The model.</param>
internal sealed class ListMyFamiliesHandler(INestSlateDb db) : IQueryHandler<ListMyFamilies, IReadOnlyList<FamilySummary>>
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<FamilySummary>> Handle(ListMyFamilies query, CancellationToken ct)
    {
        var rows = await (
            from m in db.FamilyMembers
            where m.UserId == query.UserId
            join f in db.Families on m.FamilyId equals f.Id
            select new { f.Id, f.Name, m.Role, Count = db.FamilyMembers.Count(x => x.FamilyId == f.Id) })
            .AsNoTracking().ToListAsync(ct);
        return [.. rows.Select(r => new FamilySummary(r.Id, r.Name, r.Role, r.Count)).OrderBy(r => r.Name, StringComparer.CurrentCultureIgnoreCase)];
    }
}
