using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Dashboards;
using NestSlate.Application.Families;

namespace NestSlate.Application.Devices;

/// <summary>
/// Lets a display take turns between its main board and up to four more. Allowed for the family's administrators and
/// for whoever paired the display, like choosing its board.
/// </summary>
/// <param name="FamilyId">The family.</param>
/// <param name="DeviceId">The display.</param>
/// <param name="Boards">The other boards, in order; empty shows the main board only.</param>
/// <param name="Seconds">How long each board stays on screen.</param>
/// <param name="ActorId">Who asks.</param>
public sealed record SetDeviceRotation(Guid FamilyId, Guid DeviceId, IReadOnlyList<Guid> Boards, int Seconds, Guid ActorId) : ICommand;

/// <summary>Handles <see cref="SetDeviceRotation"/>.</summary>
/// <param name="db">The database.</param>
/// <param name="displays">Tells the display to load its boards again.</param>
internal sealed class SetDeviceRotationHandler(INestSlateDb db, IDisplayNotifier displays) : ICommandHandler<SetDeviceRotation>
{
    /// <inheritdoc />
    /// <exception cref="NotFoundException"><c>device.not_found</c> or <c>dashboard.not_found</c> (another family's board).</exception>
    /// <exception cref="AccessDeniedException">A member who did not pair the display.</exception>
    public async Task Handle(SetDeviceRotation command, CancellationToken ct)
    {
        var family = await db.ForMemberAsync(command.FamilyId, command.ActorId, ct);
        var device = await db.Devices.SingleOrDefaultAsync(d => d.Id == command.DeviceId && d.FamilyId == command.FamilyId && d.RevokedAtUtc == null, ct)
            ?? throw new NotFoundException("device.not_found");
        if (!family.IsAdmin(command.ActorId) && device.PairedBy != command.ActorId) throw new AccessDeniedException();
        var boards = command.Boards ?? [];
        foreach (var id in boards.Distinct()) await db.DashboardInAsync(command.FamilyId, id, ct);
        device.SetRotation(boards, command.Seconds);
        await db.SaveChangesAsync(ct);
        await displays.BoardChangedAsync([device.Id], ct);
    }
}
