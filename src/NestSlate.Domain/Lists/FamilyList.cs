using NestSlate.Domain.Common;

namespace NestSlate.Domain.Lists;

/// <summary>
/// A family's shopping list or task list. Administrators create and delete lists; every member adds items and ticks
/// them off, in the portal only: screens just show the list (what is left to buy, or each member's progress), so
/// nobody can change it by touching a screen in the hall.
/// </summary>
public sealed class FamilyList : AggregateRoot
{
    /// <summary>Longest name.</summary>
    public const int MaxNameLength = 80;

    /// <summary>Most items on one list, done ones included.</summary>
    public const int MaxItems = 200;

    private readonly List<ListItem> _items = [];

    /// <summary>For EF Core materialisation only.</summary>
    private FamilyList() { }

    /// <summary>Creates a list.</summary>
    /// <param name="id">The list id (UUIDv7, chosen by the caller).</param>
    /// <param name="familyId">The family.</param>
    /// <param name="kind">Shopping or tasks.</param>
    /// <param name="name">Its name («Groceries», «Weekly chores»).</param>
    /// <param name="createdBy">Who creates it.</param>
    /// <param name="nowUtc">The current time in UTC.</param>
    /// <exception cref="DomainException"><c>list.name_required</c>, <c>list.name_too_long</c> or <c>list.invalid_kind</c>.</exception>
    public FamilyList(Guid id, Guid familyId, ListKind kind, string name, Guid createdBy, DateTime nowUtc)
    {
        var trimmed = (name ?? "").Trim();
        if (trimmed.Length == 0) throw new DomainException("list.name_required");
        if (trimmed.Length > MaxNameLength) throw new DomainException("list.name_too_long");
        if (!Enum.IsDefined(kind)) throw new DomainException("list.invalid_kind");
        Id = id;
        FamilyId = familyId;
        Kind = kind;
        Name = trimmed;
        CreatedBy = createdBy;
        CreatedAtUtc = nowUtc;
    }

    /// <summary>The family.</summary>
    public Guid FamilyId { get; private set; }

    /// <summary>Shopping or tasks.</summary>
    public ListKind Kind { get; private set; }

    /// <summary>Its name.</summary>
    public string Name { get; private set; } = "";

    /// <summary>Who created it.</summary>
    public Guid CreatedBy { get; private set; }

    /// <summary>When it was created, in UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>Its items, in the order they were added.</summary>
    public IReadOnlyList<ListItem> Items => _items;

    /// <summary>Adds an item.</summary>
    /// <param name="itemId">The item id (UUIDv7).</param>
    /// <param name="text">What to buy or do.</param>
    /// <param name="assigneeId">Whose task it is, a member of the family (checked by the caller); only on task lists.</param>
    /// <param name="actorId">Who adds it.</param>
    /// <param name="nowUtc">The current time in UTC.</param>
    /// <returns>The item.</returns>
    /// <exception cref="DomainException"><c>list.full</c>, <c>list.assignee_not_allowed</c>, or the item's own errors.</exception>
    public ListItem AddItem(Guid itemId, string text, Guid? assigneeId, Guid actorId, DateTime nowUtc)
    {
        if (_items.Count >= MaxItems) throw new DomainException("list.full");
        if (assigneeId is not null && Kind != ListKind.Tasks) throw new DomainException("list.assignee_not_allowed");
        var item = new ListItem(itemId, Id, text, assigneeId, actorId, nowUtc);
        _items.Add(item);
        return item;
    }

    /// <summary>Ticks an item off, or back on.</summary>
    /// <param name="itemId">The item.</param>
    /// <param name="done">Bought or done.</param>
    /// <param name="nowUtc">The current time in UTC.</param>
    /// <exception cref="DomainException"><c>list.item_not_found</c>.</exception>
    public void SetDone(Guid itemId, bool done, DateTime nowUtc) => Find(itemId).SetDone(done, nowUtc);

    /// <summary>Removes an item.</summary>
    /// <param name="itemId">The item.</param>
    /// <exception cref="DomainException"><c>list.item_not_found</c>.</exception>
    public void RemoveItem(Guid itemId) => _items.Remove(Find(itemId));

    /// <summary>Removes every ticked-off item: after shopping, or to start a new week of chores.</summary>
    /// <returns>How many were removed.</returns>
    public int ClearDone() => _items.RemoveAll(i => i.Done);

    private ListItem Find(Guid itemId) => _items.FirstOrDefault(i => i.Id == itemId) ?? throw new DomainException("list.item_not_found");
}
