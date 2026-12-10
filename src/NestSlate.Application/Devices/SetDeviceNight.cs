using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Families;
using NestSlate.Domain.Devices;

namespace NestSlate.Application.Devices;

/// <summary>
/// Sets what a display does at night (nothing, dim the board, or show only a dim clock) and when night is, in the
/// display's own time zone. Allowed for the same people who may configure the display.
/// </summary>
/// <param name="FamilyId">The family.</param>
/// <param name="DeviceId">The display.</param>
/// <param name="Mode">Off, dim or clock.</param>
/// <param name="StartMinute">Night starts, minutes after midnight.</param>
/// <param name="EndMinute">Night ends, minutes after midnight.</param>
/// <param name="ActorId">Who changes it.</param>
public sealed record SetDeviceNight(Guid FamilyId, Guid DeviceId, NightMode Mode, int StartMinute, int EndMinute, Guid ActorId) : ICommand;

/// <summary>Handles <see cref="SetDeviceNight"/>; the display is told at once.</summary>
/// <param name="db">The write model.</param>
/// <param name="displays">Tells the display to reload.</param>
internal sealed class SetDeviceNightHandler(INestSlateDb db, IDisplayNotifier displays) : ICommandHandler<SetDeviceNight>
{
    /// <inheritdoc />
    public async Task Handle(SetDeviceNight command, CancellationToken ct)
    {
        var family = await db.ForMemberAsync(command.FamilyId, command.ActorId, ct);
        var device = await db.Devices.SingleOrDefaultAsync(d => d.Id == command.DeviceId && d.FamilyId == command.FamilyId && d.RevokedAtUtc == null, ct)
            ?? throw new NotFoundException("device.not_found");
        if (!family.IsAdmin(command.ActorId) && device.PairedBy != command.ActorId) throw new AccessDeniedException();
        device.SetNight(command.Mode, command.StartMinute, command.EndMinute);
        await db.SaveChangesAsync(ct);
        await displays.BoardChangedAsync([device.Id], ct);
    }
}
