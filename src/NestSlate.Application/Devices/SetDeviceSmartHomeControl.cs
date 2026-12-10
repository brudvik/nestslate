using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Families;

namespace NestSlate.Application.Devices;

/// <summary>
/// Lets a display switch things on and off in the family's smart home, or takes that away. Family administrators
/// only, unlike the display's other settings: anyone standing at the screen can use it.
/// </summary>
/// <param name="FamilyId">The family.</param>
/// <param name="DeviceId">The display.</param>
/// <param name="Allow">Whether it may.</param>
/// <param name="ActorId">The administrator.</param>
public sealed record SetDeviceSmartHomeControl(Guid FamilyId, Guid DeviceId, bool Allow, Guid ActorId) : ICommand;

internal sealed class SetDeviceSmartHomeControlHandler(INestSlateDb db, IDisplayNotifier displays) : ICommandHandler<SetDeviceSmartHomeControl>
{
    public async Task Handle(SetDeviceSmartHomeControl command, CancellationToken ct)
    {
        await db.ForAdminAsync(command.FamilyId, command.ActorId, ct);
        var device = await db.Devices.SingleOrDefaultAsync(d => d.Id == command.DeviceId && d.FamilyId == command.FamilyId && d.RevokedAtUtc == null, ct)
            ?? throw new NotFoundException("device.not_found");
        device.AllowSmartHomeControl(command.Allow);
        await db.SaveChangesAsync(ct);
        await displays.BoardChangedAsync([device.Id], ct);
    }
}
