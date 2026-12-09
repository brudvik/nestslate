using NestSlate.Application.Abstractions;
using NestSlate.Application.Families;

namespace NestSlate.Application.Dashboards;

/// <summary>
/// Saves a board's name and whole layout from Studio. Family administrators only. Displays showing the board are
/// told at once and redraw.
/// </summary>
/// <param name="FamilyId">The family.</param>
/// <param name="DashboardId">The board.</param>
/// <param name="Name">The name.</param>
/// <param name="Widgets">The complete layout.</param>
/// <param name="ActorId">Who saves.</param>
public sealed record SaveDashboard(Guid FamilyId, Guid DashboardId, string Name, IReadOnlyList<WidgetView> Widgets, Guid ActorId) : ICommand;

/// <summary>Handles <see cref="SaveDashboard"/>.</summary>
/// <param name="db">The write model.</param>
/// <param name="clock">The current time.</param>
/// <param name="displays">Tells the displays showing the board.</param>
internal sealed class SaveDashboardHandler(INestSlateDb db, IClock clock, IDisplayNotifier displays) : ICommandHandler<SaveDashboard>
{
    /// <inheritdoc />
    public async Task Handle(SaveDashboard command, CancellationToken ct)
    {
        await db.ForAdminAsync(command.FamilyId, command.ActorId, ct);
        var board = await db.DashboardInAsync(command.FamilyId, command.DashboardId, ct);
        board.Save(command.Name, [.. (command.Widgets ?? []).Select(w => w.ToPlacement())], clock.UtcNow);
        await db.SaveChangesAsync(ct);
        await displays.BoardChangedAsync(await db.DevicesShowingAsync(board.Id, ct), ct);
    }
}
