using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Display;
using NestSlate.Application.Families;

namespace NestSlate.Application.Occasions;

/// <summary>A family administrator removes a birthday or a countdown.</summary>
/// <param name="FamilyId">The family.</param>
/// <param name="OccasionId">The occasion.</param>
/// <param name="ActorId">Who removes it.</param>
public sealed record DeleteOccasion(Guid FamilyId, Guid OccasionId, Guid ActorId) : ICommand;

/// <summary>Handles <see cref="DeleteOccasion"/>.</summary>
/// <param name="db">The write model.</param>
/// <param name="displays">Tells the screens.</param>
internal sealed class DeleteOccasionHandler(INestSlateDb db, IDisplayNotifier displays) : ICommandHandler<DeleteOccasion>
{
    /// <inheritdoc />
    /// <exception cref="NotFoundException"><c>occasion.not_found</c>.</exception>
    public async Task Handle(DeleteOccasion command, CancellationToken ct)
    {
        await db.ForAdminAsync(command.FamilyId, command.ActorId, ct);
        var occasion = await db.Occasions.SingleOrDefaultAsync(o => o.Id == command.OccasionId && o.FamilyId == command.FamilyId, ct)
            ?? throw new NotFoundException("occasion.not_found");
        db.Occasions.Remove(occasion);
        await db.SaveChangesAsync(ct);
        await displays.FamilyContentChangedAsync(db, command.FamilyId, ct);
    }
}
