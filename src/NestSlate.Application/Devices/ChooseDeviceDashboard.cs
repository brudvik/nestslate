using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Dashboards;
using NestSlate.Application.Families;

namespace NestSlate.Application.Devices;

/// <summary>
/// Chooses which board a display shows, or none. Administrators for any display, members for the ones they
/// connected (the same rule as disconnecting). The display switches at once.
/// </summary>
/// <param name="FamilyId">The family.</param>
/// <param name="DeviceId">The display.</param>
/// <param name="DashboardId">A board in the same family, or <c>null</c>.</param>
/// <param name="ActorId">Who chooses.</param>
public sealed record ChooseDeviceDashboard(Guid FamilyId, Guid DeviceId, Guid? DashboardId, Guid ActorId) : ICommand;

/// <summary>Handles <see cref="ChooseDeviceDashboard"/>.</summary>
/// <param name="db">The write model.</param>
/// <param name="displays">Tells the display.</param>
internal sealed class ChooseDeviceDashboardHandler(INestSlateDb db, IDisplayNotifier displays) : ICommandHandler<ChooseDeviceDashboard>
{
    /// <inheritdoc />
    public async Task Handle(ChooseDeviceDashboard command, CancellationToken ct)
    {
        var family = await db.ForMemberAsync(command.FamilyId, command.ActorId, ct);
        var device = await db.Devices.SingleOrDefaultAsync(d => d.Id == command.DeviceId && d.FamilyId == command.FamilyId && d.RevokedAtUtc == null, ct)
            ?? throw new NotFoundException("device.not_found");
        if (!family.IsAdmin(command.ActorId) && device.PairedBy != command.ActorId) throw new AccessDeniedException();
        if (command.DashboardId is { } dashboardId) await db.DashboardInAsync(command.FamilyId, dashboardId, ct);
        device.Show(command.DashboardId);
        await db.SaveChangesAsync(ct);
        await displays.BoardChangedAsync([device.Id], ct);
    }
}
