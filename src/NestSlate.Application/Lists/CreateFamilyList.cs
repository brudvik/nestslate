using NestSlate.Application.Abstractions;
using NestSlate.Application.Families;
using NestSlate.Domain.Lists;

namespace NestSlate.Application.Lists;

/// <summary>A family administrator creates a shopping list or a task list.</summary>
/// <param name="ListId">The new list (UUIDv7).</param>
/// <param name="FamilyId">The family.</param>
/// <param name="Kind">Shopping or tasks.</param>
/// <param name="Name">Its name.</param>
/// <param name="ActorId">Who creates it.</param>
public sealed record CreateFamilyList(Guid ListId, Guid FamilyId, ListKind Kind, string Name, Guid ActorId) : ICommand;

/// <summary>Handles <see cref="CreateFamilyList"/>.</summary>
/// <param name="db">The write model.</param>
/// <param name="clock">The current time.</param>
internal sealed class CreateFamilyListHandler(INestSlateDb db, IClock clock) : ICommandHandler<CreateFamilyList>
{
    /// <inheritdoc />
    public async Task Handle(CreateFamilyList command, CancellationToken ct)
    {
        await db.ForAdminAsync(command.FamilyId, command.ActorId, ct);
        db.FamilyLists.Add(new FamilyList(command.ListId, command.FamilyId, command.Kind, command.Name, command.ActorId, clock.UtcNow));
        await db.SaveChangesAsync(ct);
    }
}
