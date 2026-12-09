using System.Globalization;
using System.Text.Json;

namespace NestSlate.Sources;

/// <summary>
/// Turns MET Norway's Locationforecast 2.0 (compact) into what the weather widget shows: now, the next six hours and
/// the next three days (lowest and highest temperature and a symbol around midday, in the family's time zone).
/// Symbol codes are MET's (<c>partlycloudy_day</c>); the widget translates them.
/// </summary>
public static class MetForecast
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>Builds the widget's data.</summary>
    /// <param name="metJson">The answer from MET.</param>
    /// <param name="nowUtc">The current time.</param>
    /// <param name="timeZone">The time zone for days.</param>
    /// <returns>The data as JSON.</returns>
    /// <exception cref="SourceException">The answer could not be read.</exception>
    public static string Summarize(string metJson, DateTime nowUtc, TimeZoneInfo timeZone)
    {
        try
        {
            using var doc = JsonDocument.Parse(metJson);
            var series = doc.RootElement.GetProperty("properties").GetProperty("timeseries").EnumerateArray()
                .Select(Point.From).Where(p => p.Time >= nowUtc.AddHours(-1)).OrderBy(p => p.Time).ToList();
            if (series.Count == 0) throw new SourceException(SourceErrors.Unreachable);

            var current = series[0];
            var hours = series.Where(p => p.Time > current.Time && p.Symbol1h is not null).Take(6)
                .Select(p => new { time = Iso(p.Time), temperature = p.Temperature, symbol = p.Symbol1h, precipitation = p.Precipitation1h });
            var days = series.GroupBy(p => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(p.Time, timeZone)))
                .Where(g => g.Key > DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(nowUtc, timeZone)))
                .Take(3)
                .Select(g => new
                {
                    date = g.Key.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    min = g.Min(p => p.Temperature),
                    max = g.Max(p => p.Temperature),
                    symbol = g.OrderBy(p => Math.Abs(TimeZoneInfo.ConvertTimeFromUtc(p.Time, timeZone).Hour - 12)).Select(p => p.Symbol6h ?? p.Symbol1h)
                        .FirstOrDefault(s => s is not null),
                });
            var now = new
            {
                temperature = current.Temperature,
                symbol = current.Symbol1h ?? current.Symbol6h,
                windSpeed = current.Wind,
                precipitation = current.Precipitation1h,
            };
            return JsonSerializer.Serialize(new { now, hours, days }, Json);
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            throw new SourceException(SourceErrors.Unreachable);
        }
    }

    private static string Iso(DateTime utc) => utc.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);

    /// <summary>One time step from MET.</summary>
    private sealed record Point(DateTime Time, double Temperature, double Wind, string? Symbol1h, double? Precipitation1h, string? Symbol6h)
    {
        public static Point From(JsonElement e)
        {
            var data = e.GetProperty("data");
            var details = data.GetProperty("instant").GetProperty("details");
            return new Point(
                e.GetProperty("time").GetDateTime().ToUniversalTime(),
                details.GetProperty("air_temperature").GetDouble(),
                details.TryGetProperty("wind_speed", out var w) ? w.GetDouble() : 0,
                Symbol(data, "next_1_hours"),
                data.TryGetProperty("next_1_hours", out var n1) && n1.TryGetProperty("details", out var d1)
                    && d1.TryGetProperty("precipitation_amount", out var p1) ? p1.GetDouble() : null,
                Symbol(data, "next_6_hours"));
        }

        private static string? Symbol(JsonElement data, string period) =>
            data.TryGetProperty(period, out var next) && next.TryGetProperty("summary", out var s) && s.TryGetProperty("symbol_code", out var c)
                ? c.GetString() : null;
    }
}
