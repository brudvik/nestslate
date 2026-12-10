using System.Text.Json;
using System.Text.Json.Nodes;
using NestSlate.Domain.Sources;

namespace NestSlate.Application.Display;

/// <summary>
/// Combines the calendars a calendar widget shows into one list. Each event says which calendar it came from (its
/// index in <c>calendars</c>, the order chosen in Studio), so the screen can mark it with that calendar's colour.
/// </summary>
internal static class CalendarMerge
{
    /// <summary>The widget's data from its calendars' snapshots.</summary>
    /// <param name="calendars">The calendars, in the order chosen.</param>
    /// <param name="snapshots">Snapshots by key; a calendar not fetched yet has none.</param>
    /// <returns>
    /// <c>{ calendars: [{ name }], events: [...] }</c> with events sorted by start. The status is the first calendar's
    /// error, if any, so a broken link shows even when the others work; with no data at all it is that error or
    /// <c>waiting</c>.
    /// </returns>
    public static WidgetData Combine(IReadOnlyList<FamilySource> calendars, IReadOnlyDictionary<string, SourceSnapshot> snapshots)
    {
        var events = new List<(string Start, JsonNode Event)>();
        string? error = null;
        DateTime? fetched = null;
        var any = false;
        for (var i = 0; i < calendars.Count; i++)
        {
            var snap = snapshots.GetValueOrDefault(calendars[i].SnapshotKey);
            error ??= snap?.Error;
            if (snap?.Data is null) continue;
            any = true;
            // The oldest fetch is the honest age of the combined view.
            if (snap.FetchedAtUtc is { } at && (fetched is null || at < fetched)) fetched = at;
            if (JsonNode.Parse(snap.Data)?["events"] is not JsonArray list) continue;
            foreach (var e in list.OfType<JsonObject>())
            {
                var copy = e.DeepClone().AsObject();
                copy["calendar"] = i;
                events.Add((copy["start"]?.GetValue<string>() ?? "", copy));
            }
        }
        if (!any) return new WidgetData(error ?? "waiting");

        var data = new JsonObject
        {
            ["calendars"] = new JsonArray(calendars.Select(c => (JsonNode)new JsonObject { ["name"] = c.Name }).ToArray()),
            ["events"] = new JsonArray(events.OrderBy(e => e.Start, StringComparer.Ordinal).Select(e => e.Event).ToArray()),
        };
        using var doc = JsonDocument.Parse(data.ToJsonString());
        return new WidgetData(error ?? "ok", doc.RootElement.Clone(), fetched);
    }
}
