using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Families;
using NestSlate.Application.Platform;
using NestSlate.Domain.Common;
using NestSlate.Domain.Sources;

namespace NestSlate.Application.Sources;

/// <summary>
/// Adds a Min Renovasjon address as the family's waste source. Family administrators only, and only when the site
/// administrator has entered a Min Renovasjon key. The address is stored as its calendar link, encrypted like any other
/// source link, so it is shown and chosen in Studio like an ICS waste calendar.
/// </summary>
/// <param name="SourceId">The new source's id.</param>
/// <param name="FamilyId">The family.</param>
/// <param name="Name">The name the family sees, for example «Tømming hjemme».</param>
/// <param name="Municipality">Kommunenummer, from the address search.</param>
/// <param name="StreetName">Adressenavn.</param>
/// <param name="StreetCode">Adressekode.</param>
/// <param name="HouseNumber">Husnummer.</param>
/// <param name="ActorId">The family administrator.</param>
public sealed record AddWasteAddress(Guid SourceId, Guid FamilyId, string Name, string Municipality, string StreetName, int StreetCode,
    int HouseNumber, Guid ActorId) : ICommand;

/// <summary>Handles <see cref="AddWasteAddress"/>.</summary>
/// <param name="db">The database.</param>
/// <param name="secrets">Encrypts the link.</param>
/// <param name="clock">The current time.</param>
internal sealed class AddWasteAddressHandler(INestSlateDb db, ISecretProtector secrets, IClock clock) : ICommandHandler<AddWasteAddress>
{
    /// <inheritdoc />
    /// <exception cref="DomainException"><c>sources.waste_off</c> without a key; <c>source.address_invalid</c>.</exception>
    public async Task Handle(AddWasteAddress command, CancellationToken ct)
    {
        await db.ForAdminAsync(command.FamilyId, command.ActorId, ct);
        if (!await db.SourceSettings.AnyAsync(s => s.WasteKeyProtected != null, ct)) throw new DomainException("sources.waste_off");
        var address = WasteAddress.Create(command.Municipality, command.StreetName, command.StreetCode, command.HouseNumber);
        db.FamilySources.Add(new FamilySource(command.SourceId, command.FamilyId, SourceKind.Waste, command.Name,
            secrets.Protect(SecretPurposes.SourceUrl, address.CalendarUrl.AbsoluteUri), WasteAddress.Host, command.ActorId, clock.UtcNow));
        await db.SaveChangesAsync(ct);
    }
}
