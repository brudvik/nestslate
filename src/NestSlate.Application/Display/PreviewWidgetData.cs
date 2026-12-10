using NestSlate.Application.Abstractions;
using NestSlate.Application.Dashboards;
using NestSlate.Application.Families;
using NestSlate.Domain.Common;
using NestSlate.Domain.Dashboards;

namespace NestSlate.Application.Display;

/// <summary>
/// The data Studio shows in a layout while it is being edited, saved or not: the same data a screen showing it would
/// get. Any member may ask, as any member can see the family's screens. Sources are checked against the family exactly
/// as for a screen, so a layout naming another family's source sees «no source».
/// </summary>
/// <param name="FamilyId">The family.</param>
/// <param name="Widgets">The layout as it stands in Studio.</param>
/// <param name="ActorId">Who is asking.</param>
public sealed record PreviewWidgetData(Guid FamilyId, IReadOnlyList<WidgetView> Widgets, Guid ActorId) : IQuery<IReadOnlyDictionary<Guid, WidgetData>>;

/// <summary>Handles <see cref="PreviewWidgetData"/>.</summary>
/// <param name="db">The write model.</param>
/// <param name="people">Members' names, for the family's own widgets.</param>
/// <param name="smartHome">Reads smart-home widgets.</param>
/// <param name="clock">The current time.</param>
internal sealed class PreviewWidgetDataHandler(INestSlateDb db, IPeopleDirectory people, SmartHome.SmartHomeServices smartHome, IClock clock) : IQueryHandler<PreviewWidgetData, IReadOnlyDictionary<Guid, WidgetData>>
{
    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<Guid, WidgetData>> Handle(PreviewWidgetData query, CancellationToken ct)
    {
        await db.ForMemberAsync(query.FamilyId, query.ActorId, ct);
        var widgets = query.Widgets ?? [];
        if (widgets.Count > WidgetCatalog.MaxWidgets) throw new DomainException("dashboard.too_many_widgets");
        var placements = widgets.Select(w => w.ToPlacement())
            .Where(w => w.Settings.Length <= WidgetCatalog.MaxSettingsLength).ToList();
        return await WidgetDataReader.ReadAsync(db, people, smartHome, query.FamilyId, placements, clock.UtcNow, ct);
    }
}
