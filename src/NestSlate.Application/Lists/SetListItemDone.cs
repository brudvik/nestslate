using NestSlate.Application.Abstractions;
using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Display;
using NestSlate.Domain.Lists;

namespace NestSlate.Application.Lists;

/// <summary>A family member ticks an item off in the portal, or back on.</summary>
/// <param name="FamilyId">The family.</param>
/// <param name="ListId">The list.</param>
/// <param name="ItemId">The item.</param>
/// <param name="Done">Bought or done.</param>
/// <param name="ActorId">Who ticks it.</param>
public sealed record SetListItemDone(Guid FamilyId, Guid ListId, Guid ItemId, bool Done, Guid ActorId) : ICommand;

/// <summary>Handles <see cref="SetListItemDone"/>.</summary>
/// <param name="db">The write model.</param>
/// <param name="clock">The current time.</param>
/// <param name="displays">Tells the screens.</param>
internal sealed class SetListItemDoneHandler(INestSlateDb db, IClock clock, IDisplayNotifier displays) : ICommandHandler<SetListItemDone>
{
    /// <inheritdoc />
    public async Task Handle(SetListItemDone command, CancellationToken ct)
    {
        var (_, list) = await db.ListForMemberAsync(command.FamilyId, command.ListId, command.ActorId, ct);
        list.SetDone(command.ItemId, command.Done, clock.UtcNow);
        await StarsAsync(list, command.ItemId, command.Done, ct);
        await db.SaveChangesAsync(ct);
        await displays.FamilyContentChangedAsync(db, command.FamilyId, ct);
    }

    // A task given to someone earns them a star when ticked off, once; un-ticking takes it back.
    private async Task StarsAsync(FamilyList list, Guid itemId, bool done, CancellationToken ct)
    {
        var awarded = await db.StarAwards.Where(a => a.ItemId == itemId).ToListAsync(ct);
        if (!done)
        {
            db.StarAwards.RemoveRange(awarded);
            return;
        }
        var item = list.Items.Single(i => i.Id == itemId);
        if (list.Kind == ListKind.Tasks && item.AssigneeId is { } member && awarded.Count == 0)
            db.StarAwards.Add(new StarAward(list.FamilyId, member, itemId, clock.UtcNow));
    }
}
