using NestSlate.Application.Abstractions;
using NestSlate.Application.Display;

namespace NestSlate.Application.Lists;

/// <summary>A family member removes an item from a list.</summary>
/// <param name="FamilyId">The family.</param>
/// <param name="ListId">The list.</param>
/// <param name="ItemId">The item.</param>
/// <param name="ActorId">Who removes it.</param>
public sealed record RemoveListItem(Guid FamilyId, Guid ListId, Guid ItemId, Guid ActorId) : ICommand;

/// <summary>Handles <see cref="RemoveListItem"/>.</summary>
/// <param name="db">The write model.</param>
/// <param name="displays">Tells the screens.</param>
internal sealed class RemoveListItemHandler(INestSlateDb db, IDisplayNotifier displays) : ICommandHandler<RemoveListItem>
{
    /// <inheritdoc />
    public async Task Handle(RemoveListItem command, CancellationToken ct)
    {
        var (_, list) = await db.ListForMemberAsync(command.FamilyId, command.ListId, command.ActorId, ct);
        list.RemoveItem(command.ItemId);
        await db.SaveChangesAsync(ct);
        await displays.FamilyContentChangedAsync(db, command.FamilyId, ct);
    }
}
