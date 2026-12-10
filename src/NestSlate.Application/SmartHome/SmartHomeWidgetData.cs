using System.Text.Json;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Display;
using NestSlate.Domain.Dashboards;
using NestSlate.Domain.SmartHome;

namespace NestSlate.Application.SmartHome;

/// <summary>
/// Data for smart-home widgets: the chosen entities with their state now, in the order chosen. Each system is asked
/// at most once per board (and its answer is kept a few seconds by the gateway).
/// </summary>
internal static class SmartHomeWidgetData
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>Adds data for the board's smart-home widgets.</summary>
    /// <param name="db">The database.</param>
    /// <param name="gateway">Talks to the systems.</param>
    /// <param name="protector">Decrypts the keys.</param>
    /// <param name="familyId">The family.</param>
    /// <param name="widgets">The board's widgets.</param>
    /// <param name="result">The data by widget id, added to.</param>
    /// <param name="ct">Cancellation.</param>
    /// <returns>A task.</returns>
    public static async Task AddAsync(INestSlateDb db, ISmartHomeGateway gateway, ISecretProtector protector, Guid familyId,
        IReadOnlyList<WidgetPlacement> widgets, Dictionary<Guid, WidgetData> result, CancellationToken ct)
    {
        var smart = widgets.Where(w => w.Kind == "smartHome").ToList();
        if (smart.Count == 0) return;
        var targets = await SmartHomeAccess.TargetsAsync(db, protector, familyId, ct);
        var answers = new Dictionary<SmartHomeProvider, (Dictionary<string, SmartHomeEntity>? Entities, string? Error)>();
        foreach (var w in smart)
        {
            var chosen = SmartHomeAccess.EntitiesOf(w);
            if (chosen.Count == 0) { result[w.Id] = new WidgetData("no_source"); continue; }
            var entities = new List<object>();
            string? error = null;
            foreach (var reference in chosen)
            {
                var (provider, id) = SmartHomeAccess.Parse(reference)!.Value;
                if (!targets.TryGetValue(provider, out var target)) continue;
                if (!answers.TryGetValue(provider, out var answer))
                {
                    try
                    {
                        answer = ((await gateway.EntitiesAsync(target, fresh: false, ct)).ToDictionary(e => e.Id, StringComparer.Ordinal), null);
                    }
                    catch (SmartHomeException e)
                    {
                        answer = (null, e.Code);
                    }
                    answers[provider] = answer;
                }
                error ??= answer.Error;
                if (answer.Entities?.GetValueOrDefault(id) is { } e2)
                    entities.Add(new { @ref = reference, name = e2.Name, zone = e2.Zone, kind = e2.Kind, state = e2.State, unit = e2.Unit, switchable = e2.Switchable });
            }
            result[w.Id] = entities.Count == 0
                ? new WidgetData(error ?? (targets.Count == 0 ? "smarthome_off" : "no_source"))
                : new WidgetData("ok", JsonSerializer.SerializeToElement(new { entities }, Json));
        }
    }
}
