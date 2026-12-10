using System.Globalization;
using System.Text.Json;

namespace NestSlate.Sources;

/// <summary>
/// Reads Home Assistant's states (<c>GET /api/states</c>) into <see cref="SmartThing"/>s: lights, switches, locks,
/// binary sensors, numeric sensors and climate (its current temperature). Other domains are left out.
/// </summary>
public static class HomeAssistantStates
{
    /// <summary>Domains a screen may switch on and off.</summary>
    public static readonly IReadOnlySet<string> SwitchableDomains = new HashSet<string>(StringComparer.Ordinal) { "light", "switch", "fan", "input_boolean" };

    /// <summary>Reads the states.</summary>
    /// <param name="json">The array of states.</param>
    /// <returns>The things, sorted by name.</returns>
    /// <exception cref="JsonException">The answer is not what Home Assistant sends.</exception>
    public static IReadOnlyList<SmartThing> Read(string json)
    {
        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.ValueKind != JsonValueKind.Array) throw new JsonException("Expected an array of states.");
        var result = new List<SmartThing>();
        foreach (var e in doc.RootElement.EnumerateArray())
        {
            var id = Text(e, "entity_id");
            if (id is null || id.IndexOf('.') is var dot && dot <= 0) continue;
            var domain = id[..dot];
            var state = Text(e, "state");
            var attrs = e.TryGetProperty("attributes", out var a) ? a : default;
            var name = Text(attrs, "friendly_name") ?? id;
            var known = state is not (null or "unavailable" or "unknown");
            SmartThing? thing = domain switch
            {
                "light" => new(id, name, null, "light", known ? state : null, null, true),
                "switch" or "fan" or "input_boolean" => new(id, name, null, "switch", known ? state : null, null, true),
                "lock" => new(id, name, null, "lock", state is "locked" or "unlocked" ? state : null, null, false),
                "binary_sensor" => new(id, name, null, "binary", known ? state : null, null, false),
                "sensor" when double.TryParse(state, NumberStyles.Float, CultureInfo.InvariantCulture, out var n) =>
                    new(id, name, null, "sensor", n.ToString("0.##", CultureInfo.InvariantCulture), Text(attrs, "unit_of_measurement"), false),
                "climate" when Number(attrs, "current_temperature") is { } t => new(id, name, null, "sensor", t, "°C", false),
                _ => null,
            };
            if (thing is not null) result.Add(thing);
        }
        return result.OrderBy(t => t.Name, StringComparer.CurrentCulture).ToList();
    }

    private static string? Number(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number
            ? v.GetDouble().ToString("0.##", CultureInfo.InvariantCulture) : null;

    private static string? Text(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
}
