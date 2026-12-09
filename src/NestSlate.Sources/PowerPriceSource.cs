using System.Globalization;
using System.Net;
using System.Text.Json;

namespace NestSlate.Sources;

/// <summary>
/// Fetches spot prices per price area (NO1–NO5) from hvakosterstrommen.no (free, open, attribution required), for
/// today and, once published around 13:00, tomorrow. Prices are kept as NOK per kWh without VAT; the widget adds VAT
/// where it applies, since that is a display choice.
/// </summary>
/// <param name="http">An HTTP client.</param>
public sealed class PowerPriceSource(HttpClient http)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>The price endpoint; one file per day and area.</summary>
    public const string Endpoint = "https://www.hvakosterstrommen.no/api/v1/prices";

    /// <summary>Fetches today's and tomorrow's prices.</summary>
    /// <param name="area">NO1–NO5.</param>
    /// <param name="nowUtc">The current time.</param>
    /// <param name="timeZone">Norwegian time, which the price days follow.</param>
    /// <param name="ct">Cancels the fetch.</param>
    /// <returns>The data as JSON and when to fetch again.</returns>
    /// <exception cref="SourceException">Today's prices could not be fetched.</exception>
    public async Task<(string Data, DateTime NextFetchAtUtc)> FetchAsync(string area, DateTime nowUtc, TimeZoneInfo timeZone, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(nowUtc, timeZone));
        var prices = await DayAsync(area, today, ct) ?? throw new SourceException(SourceErrors.Unreachable);
        var tomorrow = await DayAsync(area, today.AddDays(1), ct);
        if (tomorrow is not null) prices.AddRange(tomorrow);

        // Tomorrow's prices are published around 13:00: look every half hour until they are there, then at midnight.
        var midnight = TimeZoneInfo.ConvertTimeToUtc(today.AddDays(1).ToDateTime(new TimeOnly(0, 5)), timeZone);
        var next = tomorrow is null ? nowUtc.AddMinutes(30) : midnight;
        return (JsonSerializer.Serialize(new { area, prices }, Json), next < midnight ? next : midnight);
    }

    /// <summary>Reads one day's answer.</summary>
    /// <param name="json">The answer.</param>
    /// <returns>Start, end (UTC) and NOK per kWh without VAT.</returns>
    public static List<PowerPrice> Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.EnumerateArray().Select(e => new PowerPrice(
            Iso(e.GetProperty("time_start").GetDateTimeOffset()),
            Iso(e.GetProperty("time_end").GetDateTimeOffset()),
            Math.Round(e.GetProperty("NOK_per_kWh").GetDouble(), 5))).ToList();
    }

    private async Task<List<PowerPrice>?> DayAsync(string area, DateOnly day, CancellationToken ct)
    {
        var url = string.Create(CultureInfo.InvariantCulture, $"{Endpoint}/{day:yyyy}/{day:MM-dd}_{area}.json");
        try
        {
            using var response = await http.GetAsync(url, ct);
            if (response.StatusCode == HttpStatusCode.NotFound) return null;
            if (!response.IsSuccessStatusCode) throw new SourceException(SourceErrors.Unreachable);
            return Parse(await response.Content.ReadAsStringAsync(ct));
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException or KeyNotFoundException && !ct.IsCancellationRequested)
        {
            throw new SourceException(SourceErrors.Unreachable);
        }
    }

    private static string Iso(DateTimeOffset t) => t.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
}

/// <summary>One price period.</summary>
/// <param name="Start">Start, UTC.</param>
/// <param name="End">End, UTC.</param>
/// <param name="Nok">NOK per kWh without VAT.</param>
public sealed record PowerPrice(string Start, string End, double Nok);
