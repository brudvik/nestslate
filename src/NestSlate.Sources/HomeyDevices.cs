using System.Globalization;
using System.Text.Json;

namespace NestSlate.Sources;

/// <summary>
/// Reads Homey Pro's devices (<c>GET /api/manager/devices/device</c>) and zones (<c>GET /api/manager/zones/zone</c>)
/// into <see cref="SmartThing"/>s: one per capability NestSlate knows how to show.
/// </summary>
public static class HomeyDevices
{
    /// <summary>Device classes whose on/off a screen may switch; heaters, locks, alarms and doors are left alone.</summary>
    public static readonly IReadOnlySet<string> SwitchableClasses = new HashSet<string>(StringComparer.Ordinal) { "light", "socket", "fan" };

    private static readonly Dictionary<string, (string Kind, string? Unit)> Shown = new(StringComparer.Ordinal)
    {
        ["onoff"] = ("switch", null),
        ["locked"] = ("lock", null),
        ["measure_temperature"] = ("sensor", "°C"),
        ["target_temperature"] = ("sensor", "°C"),
        ["measure_humidity"] = ("sensor", "%"),
        ["measure_power"] = ("sensor", "W"),
        ["measure_co2"] = ("sensor", "ppm"),
        ["measure_luminance"] = ("sensor", "lx"),
        ["alarm_contact"] = ("binary", null),
        ["alarm_motion"] = ("binary", null),
        ["alarm_water"] = ("binary", null),
        ["alarm_smoke"] = ("binary", null),
    };

    /// <summary>Reads the devices.</summary>
    /// <param name="devicesJson">The devices, keyed by id.</param>
    /// <param name="zonesJson">The zones, keyed by id; may be <c>null</c> when the key may not read zones.</param>
    /// <returns>The things, in Homey's order.</returns>
    /// <exception cref="JsonException">The answer is not what Homey sends.</exception>
    public static IReadOnlyList<SmartThing> Read(string devicesJson, string? zonesJson)
    {
        var zones = new Dictionary<string, string>(StringComparer.Ordinal);
        if (zonesJson is not null)
        {
            using var z = JsonDocument.Parse(zonesJson);
            if (z.RootElement.ValueKind == JsonValueKind.Object)
                foreach (var zone in z.RootElement.EnumerateObject())
                    if (Text(zone.Value, "name") is { } name) zones[zone.Name] = name;
        }
        using var doc = JsonDocument.Parse(devicesJson);
        if (doc.RootElement.ValueKind != JsonValueKind.Object) throw new JsonException("Expected an object of devices.");
        var result = new List<SmartThing>();
        foreach (var entry in doc.RootElement.EnumerateObject())
        {
            var d = entry.Value;
            var id = Text(d, "id") ?? entry.Name;
            var name = Text(d, "name") ?? id;
            var cls = Text(d, "class") ?? "other";
            var zone = Text(d, "zone") is { } zoneId ? zones.GetValueOrDefault(zoneId) : null;
            if (!d.TryGetProperty("capabilitiesObj", out var caps) || caps.ValueKind != JsonValueKind.Object) continue;
            var known = caps.EnumerateObject().Where(c => Shown.ContainsKey(c.Name)).ToList();
            foreach (var cap in known)
            {
                var (kind, unit) = Shown[cap.Name];
                if (cap.Name == "onoff" && cls == "light") kind = "light";
                var title = Text(cap.Value, "title");
                var label = known.Count > 1 && cap.Name != "onoff" && title is not null ? $"{name} – {title}" : name;
                var setable = !cap.Value.TryGetProperty("setable", out var s) || s.ValueKind != JsonValueKind.False;
                result.Add(new SmartThing($"{id}:{cap.Name}", label, zone, kind, State(cap.Name, cap.Value), Text(cap.Value, "units") ?? unit,
                    cap.Name == "onoff" && setable && SwitchableClasses.Contains(cls)));
            }
        }
        return result;
    }

    private static string? State(string capability, JsonElement cap)
    {
        if (!cap.TryGetProperty("value", out var v)) return null;
        return v.ValueKind switch
        {
            JsonValueKind.True => capability == "locked" ? "locked" : "on",
            JsonValueKind.False => capability == "locked" ? "unlocked" : "off",
            JsonValueKind.Number => v.GetDouble().ToString("0.##", CultureInfo.InvariantCulture),
            _ => null,
        };
    }

    private static string? Text(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
}
