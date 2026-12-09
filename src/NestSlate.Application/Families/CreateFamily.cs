using NestSlate.Application.Abstractions;
using NestSlate.Domain.Families;

namespace NestSlate.Application.Families;

/// <summary>Creates a family; the creator becomes its first administrator. Only family administrators may (checked by the API).</summary>
/// <param name="FamilyId">The new family's id (UUIDv7, chosen by the caller).</param>
/// <param name="Name">The family's name.</param>
/// <param name="CreatedBy">The family administrator creating it.</param>
/// <param name="Locale">Default language for the family's displays.</param>
public sealed record CreateFamily(Guid FamilyId, string Name, Guid CreatedBy, string Locale) : ICommand;

/// <summary>Handles <see cref="CreateFamily"/>.</summary>
/// <param name="db">The write model.</param>
/// <param name="clock">The current time.</param>
internal sealed class CreateFamilyHandler(INestSlateDb db, IClock clock) : ICommandHandler<CreateFamily>
{
    /// <inheritdoc />
    public async Task Handle(CreateFamily command, CancellationToken ct)
    {
        db.Families.Add(new Family(command.FamilyId, command.Name, command.CreatedBy, clock.UtcNow, locale: command.Locale));
        await db.SaveChangesAsync(ct);
    }
}
