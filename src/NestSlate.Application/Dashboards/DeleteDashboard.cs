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
        var showing = await db.FamilyDevicesShowingAsync(board.Id, ct);
        var affected = showing.Select(d => d.Id).ToList();
        // The next board in a rotation takes over; a display with no other board shows none.
        foreach (var device in showing) device.Forget(board.Id);
        db.Dashboards.Remove(board);
        await db.SaveChangesAsync(ct);
        await displays.BoardChangedAsync(affected, ct);
    }
}
