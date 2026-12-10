using NestSlate.Application.Abstractions;
using NestSlate.Application.Display;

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
        await db.SaveChangesAsync(ct);
        await displays.FamilyContentChangedAsync(db, command.FamilyId, ct);
    }
}
