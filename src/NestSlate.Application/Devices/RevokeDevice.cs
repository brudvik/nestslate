using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Families;

namespace NestSlate.Application.Devices;

/// <summary>
/// Revokes a display's access. Administrators may revoke any display in the family, members the ones they connected.
/// The display is told at once, locks and shows a new code; every later call with its token is refused.
/// </summary>
/// <param name="FamilyId">The family that owns the device; a device in another family is never found.</param>
/// <param name="DeviceId">The device to revoke.</param>
/// <param name="RevokedBy">The member revoking access.</param>
public sealed record RevokeDevice(Guid FamilyId, Guid DeviceId, Guid RevokedBy) : ICommand;

/// <summary>Handles <see cref="RevokeDevice"/>.</summary>
/// <param name="db">The write model.</param>
/// <param name="clock">The current time.</param>
/// <param name="displays">Tells the display and closes its connections.</param>
internal sealed class RevokeDeviceHandler(INestSlateDb db, IClock clock, IDisplayNotifier displays) : ICommandHandler<RevokeDevice>
{
    /// <inheritdoc />
    public async Task Handle(RevokeDevice command, CancellationToken ct)
    {
        var family = await db.ForMemberAsync(command.FamilyId, command.RevokedBy, ct);
        var device = await db.Devices.SingleOrDefaultAsync(d => d.Id == command.DeviceId && d.FamilyId == command.FamilyId, ct)
            ?? throw new NotFoundException("device.not_found");
        if (!family.IsAdmin(command.RevokedBy) && device.PairedBy != command.RevokedBy) throw new AccessDeniedException();
        device.Revoke(command.RevokedBy, clock.UtcNow);
        await db.SaveChangesAsync(ct);
        await displays.RevokedAsync(device.Id, ct);
    }
}
