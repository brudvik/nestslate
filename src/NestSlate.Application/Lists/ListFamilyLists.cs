using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Families;
using NestSlate.Domain.Lists;

namespace NestSlate.Application.Lists;

/// <summary>The family's lists with their items, for a member.</summary>
/// <param name="FamilyId">The family.</param>
/// <param name="ActorId">Who asks.</param>
public sealed record ListFamilyLists(Guid FamilyId, Guid ActorId) : IQuery<IReadOnlyList<FamilyListView>>;

/// <summary>A list as the portal shows it.</summary>
/// <param name="Id">The list.</param>
/// <param name="Kind">Shopping or tasks.</param>
/// <param name="Name">Its name.</param>
/// <param name="Items">Its items, in the order they were added.</param>
public sealed record FamilyListView(Guid Id, ListKind Kind, string Name, IReadOnlyList<ListItemView> Items);

/// <summary>An item as the portal shows it.</summary>
/// <param name="Id">The item.</param>
/// <param name="Text">What to buy or do.</param>
/// <param name="AssigneeId">Whose task it is, or <c>null</c>.</param>
/// <param name="AssigneeName">Their name, or <c>null</c> (also when they have left the family).</param>
/// <param name="Done">Bought or done.</param>
public sealed record ListItemView(Guid Id, string Text, Guid? AssigneeId, string? AssigneeName, bool Done);

/// <summary>Handles <see cref="ListFamilyLists"/>.</summary>
/// <param name="db">The write model.</param>
/// <param name="people">Members' names.</param>
internal sealed class ListFamilyListsHandler(INestSlateDb db, IPeopleDirectory people) : IQueryHandler<ListFamilyLists, IReadOnlyList<FamilyListView>>
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<FamilyListView>> Handle(ListFamilyLists query, CancellationToken ct)
    {
        await db.ForMemberAsync(query.FamilyId, query.ActorId, ct);
        var names = (await people.FamilyMembersAsync(query.FamilyId, ct)).ToDictionary(m => m.UserId, m => m.DisplayName);
        var lists = await db.FamilyLists.AsNoTracking().Include(l => l.Items).Where(l => l.FamilyId == query.FamilyId).OrderBy(l => l.Name).ToListAsync(ct);
        return lists.Select(l => new FamilyListView(l.Id, l.Kind, l.Name, l.Items.OrderBy(i => i.CreatedAtUtc).ThenBy(i => i.Id)
            .Select(i => new ListItemView(i.Id, i.Text, i.AssigneeId, i.AssigneeId is { } a ? names.GetValueOrDefault(a) : null, i.Done)).ToList())).ToList();
    }
}
