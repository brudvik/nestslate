using Microsoft.EntityFrameworkCore;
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
/// <param name="Layouts">Its other layouts for parts of the day; <c>null</c> keeps those it has.</param>
public sealed record SaveDashboard(Guid FamilyId, Guid DashboardId, string Name, IReadOnlyList<WidgetView> Widgets, Guid ActorId,
    IReadOnlyList<LayoutView>? Layouts = null) : ICommand;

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
        var widgets = (command.Widgets ?? []).Select(w => w.ToPlacement()).ToList();
        var layouts = command.Layouts?.Select(l => l.ToLayout()).ToList() ?? [.. board.Layouts];
        board.Save(command.Name, widgets, layouts, clock.UtcNow);
        await CheckSourcesAsync(command.FamilyId, [.. widgets, .. board.Layouts.SelectMany(l => l.Widgets)], ct);
        await db.SaveChangesAsync(ct);
        await displays.BoardChangedAsync(await db.DevicesShowingAsync(board.Id, ct), ct);
    }

    /// <summary>
    /// Calendar and waste widgets may only use the family's own sources of the right kind, and a calendar widget at
    /// most <see cref="Sources.WidgetSources.MaxCalendars"/> of them.
    /// </summary>
    private async Task CheckSourcesAsync(Guid familyId, IReadOnlyList<Domain.Dashboards.WidgetPlacement> widgets, CancellationToken ct)
    {
        if (widgets.Any(w => Sources.WidgetSources.SourcesOf(w).Count > Sources.WidgetSources.MaxCalendars))
        {
            throw new Domain.Common.DomainException("dashboard.too_many_calendars");
        }
        var used = widgets.SelectMany(Sources.WidgetSources.SourcesOf).ToList();
        if (used.Count == 0) return;
        var own = await db.FamilySources.Where(s => s.FamilyId == familyId).Select(s => new { s.Id, s.Kind }).ToListAsync(ct);
        if (used.Any(u => !own.Any(o => o.Id == u.Id && o.Kind == u.Kind))) throw new Domain.Common.DomainException("dashboard.unknown_source");
    }
}
