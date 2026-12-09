using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Families;

namespace NestSlate.Application.Dashboards;

/// <summary>Deletes a board. Family administrators only. Displays that showed it show no board until given another.</summary>
/// <param name="FamilyId">The family.</param>
/// <param name="DashboardId">The board.</param>
/// <param name="ActorId">Who deletes it.</param>
public sealed record DeleteDashboard(Guid FamilyId, Guid DashboardId, Guid ActorId) : ICommand;

/// <summary>Handles <see cref="DeleteDashboard"/>.</summary>
/// <param name="db">The write model.</param>
/// <param name="displays">Tells the displays that showed it.</param>
internal sealed class DeleteDashboardHandler(INestSlateDb db, IDisplayNotifier displays) : ICommandHandler<DeleteDashboard>
{
    /// <inheritdoc />
    public async Task Handle(DeleteDashboard command, CancellationToken ct)
    {
        await db.ForAdminAsync(command.FamilyId, command.ActorId, ct);
        var board = await db.DashboardInAsync(command.FamilyId, command.DashboardId, ct);
        var affected = await db.DevicesShowingAsync(board.Id, ct);
        foreach (var device in await db.Devices.Where(d => d.DashboardId == board.Id).ToListAsync(ct)) device.Show(null);
        db.Dashboards.Remove(board);
        await db.SaveChangesAsync(ct);
        await displays.BoardChangedAsync(affected, ct);
    }
}
