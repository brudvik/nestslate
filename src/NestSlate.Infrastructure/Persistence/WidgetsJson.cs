using System.Text.Json;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using NestSlate.Domain.Dashboards;

namespace NestSlate.Infrastructure.Persistence;

/// <summary>
/// A board's widgets as one JSON column. The layout is always read and saved whole, so a table per widget would only
/// add joins; the domain checks the layout before it is stored.
/// </summary>
internal static class WidgetsJson
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    /// <summary>Serialises the widget list to JSON text and back.</summary>
    public static readonly ValueConverter<List<WidgetPlacement>, string> Converter = new(
        v => JsonSerializer.Serialize(v, Options),
        v => JsonSerializer.Deserialize<List<WidgetPlacement>>(v, Options) ?? new List<WidgetPlacement>());

    /// <summary>Compares by content, so replacing the list with an equal one writes nothing.</summary>
    public static readonly ValueComparer<List<WidgetPlacement>> Comparer = new(
        (a, b) => a!.SequenceEqual(b!),
        v => v.Aggregate(0, (hash, w) => HashCode.Combine(hash, w.GetHashCode())),
        v => v.ToList());
}
