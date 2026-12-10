using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Domain.Dashboards;
using NestSlate.Domain.SmartHome;
using System.Text.Json;

namespace NestSlate.Application.SmartHome;

/// <summary>
/// Shared rules for smart-home widgets: how a widget names what it shows (<c>homey:…</c>, <c>ha:…</c>), and the family's
/// connections with their keys decrypted for one call.
/// </summary>
internal static class SmartHomeAccess
{
    /// <summary>The purpose the keys are encrypted with.</summary>
    public const string Purpose = "smarthome";

    /// <summary>The most entities one widget shows.</summary>
    public const int MaxEntities = 12;

    /// <summary>The prefix for a system in widget settings.</summary>
    /// <param name="provider">The system.</param>
    /// <returns><c>homey</c> or <c>ha</c>.</returns>
    public static string Prefix(SmartHomeProvider provider) => provider == SmartHomeProvider.Homey ? "homey" : "ha";

    /// <summary>Splits a widget's entity reference into system and the system's own id.</summary>
    /// <param name="reference">Such as <c>homey:1f2e…:onoff</c> or <c>ha:light.kitchen</c>.</param>
    /// <returns>The pair, or <c>null</c> when it is not one.</returns>
    public static (SmartHomeProvider Provider, string Id)? Parse(string reference)
    {
        var at = reference.IndexOf(':');
        if (at <= 0 || at == reference.Length - 1) return null;
        var id = reference[(at + 1)..];
        return reference[..at] switch
        {
            "homey" => (SmartHomeProvider.Homey, id),
            "ha" => (SmartHomeProvider.HomeAssistant, id),
            _ => null,
        };
    }

    /// <summary>The entities a widget is set to show, in order.</summary>
    /// <param name="widget">A smart-home widget.</param>
    /// <returns>Their references, at most <see cref="MaxEntities"/>.</returns>
    public static IReadOnlyList<string> EntitiesOf(WidgetPlacement widget)
    {
        try
        {
            using var doc = JsonDocument.Parse(widget.Settings);
            if (!doc.RootElement.TryGetProperty("entities", out var list) || list.ValueKind != JsonValueKind.Array) return [];
            return list.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.String).Select(e => e.GetString()!)
                .Where(r => Parse(r) is not null).Distinct().Take(MaxEntities).ToList();
        }
        catch (JsonException)
        {
            return [];
        }
    }

    /// <summary>A family's connections, ready to use.</summary>
    /// <param name="db">The database.</param>
    /// <param name="protector">Decrypts the keys.</param>
    /// <param name="familyId">The family.</param>
    /// <param name="ct">Cancellation.</param>
    /// <returns>The targets by system.</returns>
    public static async Task<Dictionary<SmartHomeProvider, SmartHomeTarget>> TargetsAsync(INestSlateDb db, ISecretProtector protector,
        Guid familyId, CancellationToken ct)
    {
        var connections = await db.SmartHomeConnections.AsNoTracking().Where(c => c.FamilyId == familyId).ToListAsync(ct);
        return connections.ToDictionary(c => c.Provider,
            c => new SmartHomeTarget(c.Id, c.Provider, c.BaseUrl, protector.Unprotect(Purpose, c.TokenProtected)));
    }
}
