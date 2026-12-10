using NestSlate.Application.Abstractions;
using NestSlate.Application.Display;
using NestSlate.Domain.Common;

namespace NestSlate.Application.Lists;

/// <summary>A family member adds something to buy, or a chore (perhaps for one member), to a list.</summary>
/// <param name="ItemId">The new item (UUIDv7).</param>
/// <param name="FamilyId">The family.</param>
/// <param name="ListId">The list.</param>
/// <param name="Text">What to buy or do.</param>
/// <param name="AssigneeId">Whose task it is, a member of the family; only on task lists.</param>
/// <param name="ActorId">Who adds it.</param>
public sealed record AddListItem(Guid ItemId, Guid FamilyId, Guid ListId, string Text, Guid? AssigneeId, Guid ActorId) : ICommand;

/// <summary>Handles <see cref="AddListItem"/>.</summary>
/// <param name="db">The write model.</param>
/// <param name="clock">The current time.</param>
/// <param name="displays">Tells the screens.</param>
internal sealed class AddListItemHandler(INestSlateDb db, IClock clock, IDisplayNotifier displays) : ICommandHandler<AddListItem>
{
    /// <inheritdoc />
    /// <exception cref="DomainException"><c>list.assignee_not_member</c>, or the list's own errors.</exception>
    public async Task Handle(AddListItem command, CancellationToken ct)
    {
        var (family, list) = await db.ListForMemberAsync(command.FamilyId, command.ListId, command.ActorId, ct);
        if (command.AssigneeId is { } assignee && family.MemberFor(assignee) is null) throw new DomainException("list.assignee_not_member");
        db.ListItems.Add(list.AddItem(command.ItemId, command.Text, command.AssigneeId, command.ActorId, clock.UtcNow));
        await db.SaveChangesAsync(ct);
        await displays.FamilyContentChangedAsync(db, command.FamilyId, ct);
    }
}
