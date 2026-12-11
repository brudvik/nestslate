using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Application.SmartHome;
using NestSlate.Application.Sources;
using NestSlate.Domain.Dashboards;

namespace NestSlate.Application.Display;

/// <summary>The data for one widget on a display.</summary>
/// <param name="Status">
/// <c>ok</c>, <c>waiting</c> (not fetched yet), <c>no_source</c> (nothing chosen in Studio), <c>weather_off</c> or
/// <c>transit_off</c> (the site administrator has not set the MET contact or Entur client name) or an error code; data may still be there from an earlier fetch.
/// </param>
/// <param name="Data">The data in the widget's shape, or <c>null</c>.</param>
/// <param name="FetchedAtUtc">When it was fetched.</param>
public sealed record WidgetData(string Status, JsonElement? Data = null, DateTime? FetchedAtUtc = null);

/// <summary>Collects the data for a board's widgets from the snapshots, checking that sources belong to the family.</summary>
internal static class WidgetDataReader
{
    /// <summary>The data per widget id, for widgets that use a source.</summary>
    /// <param name="db">The write model.</param>
    /// <param name="people">Members' names, for the family's own widgets.</param>
    /// <param name="smartHome">Reads smart-home widgets.</param>
    /// <param name="familyId">The display's family.</param>
    /// <param name="widgets">The board's widgets.</param>
    /// <param name="nowUtc">The current time.</param>
    /// <param name="ct">Cancels the read.</param>
    /// <returns>The data by widget id.</returns>
    public static async Task<Dictionary<Guid, WidgetData>> ReadAsync(INestSlateDb db, IPeopleDirectory people, SmartHomeServices smartHome, Guid familyId,
        IReadOnlyList<WidgetPlacement> widgets, DateTime nowUtc, CancellationToken ct)
    {
        var settings = await db.SourceSettings.AsNoTracking().SingleOrDefaultAsync(ct);
        var weatherOn = settings?.MetContact is not null;
        var transitOn = settings?.EnturClientName is not null;
        var sources = await db.FamilySources.AsNoTracking().Where(s => s.FamilyId == familyId).ToDictionaryAsync(s => s.Id, ct);
        var keys = new Dictionary<Guid, string?>();
        var calendars = new Dictionary<Guid, List<Domain.Sources.FamilySource>>();
        var result = new Dictionary<Guid, WidgetData>();
        var power = new HashSet<Guid>();
        foreach (var w in widgets)
        {
            if (w.Kind == "weather")
            {
                var place = WidgetSources.PlaceOf(w);
                if (place is null) result[w.Id] = new WidgetData("no_source");
                else if (!weatherOn) result[w.Id] = new WidgetData("weather_off");
                else keys[w.Id] = place.Key;
            }
            else if (w.Kind == "power")
            {
                power.Add(w.Id);
                if (WidgetSources.PowerAreaOf(w) is { } area) keys[w.Id] = WidgetSources.PowerKey(area);
                else result[w.Id] = new WidgetData("no_source");
            }
            else if (w.Kind == "transit")
            {
                var stop = WidgetSources.StopOf(w);
                if (stop is null) result[w.Id] = new WidgetData("no_source");
                else if (!transitOn) result[w.Id] = new WidgetData("transit_off");
                else keys[w.Id] = WidgetSources.TransitKey(stop);
            }
            else if (w.Kind is "calendar" or "waste" or "news")
            {
                // A source id from another family, or of the wrong kind, is treated as none.
                var own = WidgetSources.SourcesOf(w).Take(WidgetSources.MaxCalendars)
                    .Select(s => sources.TryGetValue(s.Id, out var found) && found.Kind == s.Kind ? found : null).OfType<Domain.Sources.FamilySource>().ToList();
                if (own.Count == 0) result[w.Id] = new WidgetData("no_source");
                else if (w.Kind == "calendar") calendars[w.Id] = own;
                else keys[w.Id] = own[0].SnapshotKey;
            }
        }

        var wanted = keys.Values.OfType<string>().Concat(calendars.Values.SelectMany(c => c.Select(s => s.SnapshotKey))).Distinct().ToList();
        var snapshots = await db.SourceSnapshots.AsNoTracking().Where(s => wanted.Contains(s.Key)).ToDictionaryAsync(s => s.Key, ct);
        foreach (var (widgetId, key) in keys)
        {
            var snap = key is null ? null : snapshots.GetValueOrDefault(key);
            if (snap?.Data is null) { result[widgetId] = new WidgetData(snap?.Error ?? "waiting"); continue; }
            result[widgetId] = new WidgetData(snap.Error ?? "ok", power.Contains(widgetId) ? WithRates(snap.Data, settings) : Parse(snap.Data), snap.FetchedAtUtc);
        }
        foreach (var (widgetId, chosen) in calendars) result[widgetId] = CalendarMerge.Combine(chosen, snapshots);
        await FamilyWidgetData.AddAsync(db, people, familyId, widgets, result, nowUtc, ct);
        await SmartHome.SmartHomeWidgetData.AddAsync(db, smartHome.Gateway, smartHome.Protector, familyId, widgets, result, ct);
        return result;
    }

    /// <summary>Stored JSON as an element that outlives its document.</summary>
    /// <param name="json">The JSON.</param>
    /// <returns>The element.</returns>
    private static JsonElement Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.Clone();
    }

    /// <summary>
    /// Power prices with the site's rates for strømstøtte and Norgespris added, so every screen works out what the family
    /// pays from the rates the site administrator keeps current.
    /// </summary>
    /// <param name="json">The stored prices.</param>
    /// <param name="settings">The platform settings, or <c>null</c> for the defaults.</param>
    /// <returns>The prices with <c>rates</c>.</returns>
    private static JsonElement WithRates(string json, Domain.Platform.SourceSettings? settings)
    {
        var node = JsonNode.Parse(json)!.AsObject();
        var rates = Platform.PowerRates.Of(settings);
        node["rates"] = new JsonObject
        {
            ["supportThresholdNok"] = rates.SupportThresholdNok,
            ["supportShare"] = rates.SupportPercent / 100m,
            ["norgesprisNok"] = rates.NorgesprisNok,
        };
        return JsonSerializer.SerializeToElement(node);
    }
}
