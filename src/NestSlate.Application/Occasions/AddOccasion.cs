using NestSlate.Application.Abstractions;
using NestSlate.Application.Display;
using NestSlate.Application.Families;
using NestSlate.Domain.Occasions;

namespace NestSlate.Application.Occasions;

/// <summary>A family administrator adds a birthday or a countdown.</summary>
/// <param name="OccasionId">The new occasion (UUIDv7).</param>
/// <param name="FamilyId">The family.</param>
/// <param name="Kind">Birthday or countdown.</param>
/// <param name="Name">Whose birthday, or what is coming.</param>
/// <param name="Month">Month, 1–12.</param>
/// <param name="Day">Day of the month.</param>
/// <param name="Year">Birth year (optional) or the countdown's year.</param>
/// <param name="ActorId">Who adds it.</param>
public sealed record AddOccasion(Guid OccasionId, Guid FamilyId, OccasionKind Kind, string Name, int Month, int Day, int? Year, Guid ActorId) : ICommand;

/// <summary>Handles <see cref="AddOccasion"/>.</summary>
/// <param name="db">The write model.</param>
/// <param name="clock">The current time.</param>
/// <param name="displays">Tells the screens.</param>
internal sealed class AddOccasionHandler(INestSlateDb db, IClock clock, IDisplayNotifier displays) : ICommandHandler<AddOccasion>
{
    /// <inheritdoc />
    public async Task Handle(AddOccasion command, CancellationToken ct)
    {
        await db.ForAdminAsync(command.FamilyId, command.ActorId, ct);
        db.Occasions.Add(new Occasion(command.OccasionId, command.FamilyId, command.Kind, command.Name, command.Month, command.Day, command.Year,
            command.ActorId, clock.UtcNow));
        await db.SaveChangesAsync(ct);
        await displays.FamilyContentChangedAsync(db, command.FamilyId, ct);
    }
}
