using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Families;

namespace NestSlate.Application.Devices;

/// <summary>
/// Renames a display and gives it its own language and time zone (or the family's again). Allowed for the same people
/// who may choose its board: administrators for every display, members for displays they connected themselves.
/// </summary>
/// <param name="FamilyId">The family.</param>
/// <param name="DeviceId">The display.</param>
/// <param name="Name">Its new name.</param>
/// <param name="Locale"><c>nb</c>, <c>en</c>, or <c>null</c> for the family's.</param>
/// <param name="TimeZone">An IANA time zone, or <c>null</c> for the family's.</param>
/// <param name="ActorId">Who changes it.</param>
public sealed record ConfigureDevice(Guid FamilyId, Guid DeviceId, string Name, string? Locale, string? TimeZone, Guid ActorId) : ICommand;

/// <summary>Handles <see cref="ConfigureDevice"/>; the display is told at once and redraws in its new language.</summary>
/// <param name="db">The write model.</param>
/// <param name="displays">Tells the display to reload.</param>
internal sealed class ConfigureDeviceHandler(INestSlateDb db, IDisplayNotifier displays) : ICommandHandler<ConfigureDevice>
{
    /// <inheritdoc />
    public async Task Handle(ConfigureDevice command, CancellationToken ct)
    {
        var family = await db.ForMemberAsync(command.FamilyId, command.ActorId, ct);
        var device = await db.Devices.SingleOrDefaultAsync(d => d.Id == command.DeviceId && d.FamilyId == command.FamilyId && d.RevokedAtUtc == null, ct)
            ?? throw new NotFoundException("device.not_found");
        if (!family.IsAdmin(command.ActorId) && device.PairedBy != command.ActorId) throw new AccessDeniedException();
        device.Configure(command.Name, command.Locale, command.TimeZone);
        await db.SaveChangesAsync(ct);
        // The display re-reads its status (language, time zone, name) on `board`.
        await displays.BoardChangedAsync([device.Id], ct);
    }
}
