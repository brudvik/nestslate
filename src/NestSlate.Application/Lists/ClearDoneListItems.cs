using NestSlate.Application.Abstractions;
using NestSlate.Application.Display;

namespace NestSlate.Application.Lists;

/// <summary>A family member clears every ticked-off item from a list: after shopping, or to start a new week.</summary>
/// <param name="FamilyId">The family.</param>
/// <param name="ListId">The list.</param>
/// <param name="ActorId">Who clears it.</param>
public sealed record ClearDoneListItems(Guid FamilyId, Guid ListId, Guid ActorId) : ICommand;

/// <summary>Handles <see cref="ClearDoneListItems"/>.</summary>
/// <param name="db">The write model.</param>
/// <param name="displays">Tells the screens.</param>
internal sealed class ClearDoneListItemsHandler(INestSlateDb db, IDisplayNotifier displays) : ICommandHandler<ClearDoneListItems>
{
    /// <inheritdoc />
    public async Task Handle(ClearDoneListItems command, CancellationToken ct)
    {
        var (_, list) = await db.ListForMemberAsync(command.FamilyId, command.ListId, command.ActorId, ct);
        if (list.ClearDone() == 0) return;
        await db.SaveChangesAsync(ct);
        await displays.FamilyContentChangedAsync(db, command.FamilyId, ct);
    }
}
