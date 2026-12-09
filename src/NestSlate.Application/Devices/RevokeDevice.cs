using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;

namespace NestSlate.Application.Devices;

public sealed record RevokeDevice(Guid FamilyId, Guid DeviceId, Guid RevokedBy) : ICommand;

internal sealed class RevokeDeviceHandler(INestSlateDb db, IClock clock) : ICommandHandler<RevokeDevice>
{
    public async Task Handle(RevokeDevice command, CancellationToken ct)
    {
        // TODO: permission check (ManageDevices in FamilyId) once Identity and roles are in place.
        var device = await db.Devices.SingleAsync(d => d.Id == command.DeviceId && d.FamilyId == command.FamilyId, ct);
        device.Revoke(command.RevokedBy, clock.UtcNow);
        await db.SaveChangesAsync(ct);
    }
}
