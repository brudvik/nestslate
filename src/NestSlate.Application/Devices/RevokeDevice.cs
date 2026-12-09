using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;

namespace NestSlate.Application.Devices;

/// <summary>Revokes a display's access. The display locks within a second and shows a new QR code.</summary>
/// <param name="FamilyId">The family that owns the device; a device in another family is never found.</param>
/// <param name="DeviceId">The device to revoke.</param>
/// <param name="RevokedBy">The member or administrator revoking access.</param>
public sealed record RevokeDevice(Guid FamilyId, Guid DeviceId, Guid RevokedBy) : ICommand;

/// <summary>Handles <see cref="RevokeDevice"/>.</summary>
/// <param name="db">The write model.</param>
/// <param name="clock">The current time.</param>
internal sealed class RevokeDeviceHandler(INestSlateDb db, IClock clock) : ICommandHandler<RevokeDevice>
{
    /// <inheritdoc />
    public async Task Handle(RevokeDevice command, CancellationToken ct)
    {
        // TODO: permission check (ManageDevices in FamilyId) when family membership is in place.
        var device = await db.Devices.SingleAsync(d => d.Id == command.DeviceId && d.FamilyId == command.FamilyId, ct);
        device.Revoke(command.RevokedBy, clock.UtcNow);
        await db.SaveChangesAsync(ct);
    }
}
