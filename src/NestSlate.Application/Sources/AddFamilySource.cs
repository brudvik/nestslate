using NestSlate.Application.Abstractions;
using NestSlate.Application.Families;
using NestSlate.Application.Platform;
using NestSlate.Domain.Sources;

namespace NestSlate.Application.Sources;

/// <summary>A family administrator adds an ICS link (calendar or waste collection). The link is stored encrypted.</summary>
/// <param name="SourceId">The new source (UUIDv7).</param>
/// <param name="FamilyId">The family.</param>
/// <param name="Kind">Calendar or waste.</param>
/// <param name="Name">Name shown in Studio.</param>
/// <param name="Url">The ICS link.</param>
/// <param name="ActorId">Who adds it.</param>
public sealed record AddFamilySource(Guid SourceId, Guid FamilyId, SourceKind Kind, string Name, string Url, Guid ActorId) : ICommand;

/// <summary>Handles <see cref="AddFamilySource"/>.</summary>
/// <param name="db">The write model.</param>
/// <param name="secrets">Encrypts the link.</param>
/// <param name="clock">The current time.</param>
internal sealed class AddFamilySourceHandler(INestSlateDb db, ISecretProtector secrets, IClock clock) : ICommandHandler<AddFamilySource>
{
    /// <inheritdoc />
    public async Task Handle(AddFamilySource command, CancellationToken ct)
    {
        await db.ForAdminAsync(command.FamilyId, command.ActorId, ct);
        if (!Enum.IsDefined(command.Kind)) throw new Domain.Common.DomainException("source.invalid_kind");
        var url = SourceLink.Normalize(command.Url);
        db.FamilySources.Add(new FamilySource(command.SourceId, command.FamilyId, command.Kind, command.Name,
            secrets.Protect(SecretPurposes.SourceUrl, url.AbsoluteUri), url.Host, command.ActorId, clock.UtcNow));
        await db.SaveChangesAsync(ct);
    }
}
