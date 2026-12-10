using NestSlate.Application.Abstractions;
using NestSlate.Application.Display;

namespace NestSlate.Application.Lists;

/// <summary>A family administrator deletes a list and its items; widgets showing it then ask for another.</summary>
/// <param name="FamilyId">The family.</param>
/// <param name="ListId">The list.</param>
/// <param name="ActorId">Who deletes it.</param>
public sealed record DeleteFamilyList(Guid FamilyId, Guid ListId, Guid ActorId) : ICommand;

/// <summary>Handles <see cref="DeleteFamilyList"/>.</summary>
/// <param name="db">The write model.</param>
/// <param name="displays">Tells the screens.</param>
internal sealed class DeleteFamilyListHandler(INestSlateDb db, IDisplayNotifier displays) : ICommandHandler<DeleteFamilyList>
{
    /// <inheritdoc />
    /// <exception cref="AccessDeniedException">Not an administrator.</exception>
    public async Task Handle(DeleteFamilyList command, CancellationToken ct)
    {
        var (family, list) = await db.ListForMemberAsync(command.FamilyId, command.ListId, command.ActorId, ct);
        if (!family.IsAdmin(command.ActorId)) throw new AccessDeniedException();
        db.FamilyLists.Remove(list);
        await db.SaveChangesAsync(ct);
        await displays.FamilyContentChangedAsync(db, command.FamilyId, ct);
    }
}
