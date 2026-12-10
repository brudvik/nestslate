using System.Text.Json;

namespace NestSlate.Sources;

/// <summary>An address from Kartverket's address register, with what Min Renovasjon needs to find it.</summary>
/// <param name="Text">The address as written, for example <c>Storgata 12B</c>.</param>
/// <param name="PostalPlace">Postnummer and poststed, for example <c>3181 HORTEN</c>.</param>
/// <param name="Municipality">Kommunenummer.</param>
/// <param name="StreetName">Adressenavn.</param>
/// <param name="StreetCode">Adressekode (gatekode).</param>
/// <param name="HouseNumber">Nummer, without letter.</param>
public sealed record Address(string Text, string PostalPlace, string Municipality, string StreetName, int StreetCode, int HouseNumber);

/// <summary>
/// Searches Kartverket's open address register (<c>ws.geonorge.no/adresser</c>): no key, no account. Only the search text
/// is sent, never who is searching.
/// </summary>
/// <param name="http">A client for Kartverket.</param>
public sealed class AddressSearch(HttpClient http)
{
    /// <summary>The address search.</summary>
    public const string Endpoint = "https://ws.geonorge.no/adresser/v1/sok";

    /// <summary>Finds addresses matching what someone typed.</summary>
    /// <param name="query">For example <c>Storgata 12 Horten</c>; under two characters gives nothing.</param>
    /// <param name="ct">Cancellation.</param>
    /// <returns>Up to eight addresses.</returns>
    /// <exception cref="SourceException"><see cref="SourceErrors.Unreachable"/>.</exception>
    public async Task<IReadOnlyList<Address>> SearchAsync(string query, CancellationToken ct)
    {
        var text = (query ?? "").Trim();
        if (text.Length < 2) return [];
        var url = $"{Endpoint}?sok={Uri.EscapeDataString(text[..Math.Min(text.Length, 80)])}&treffPerSide=8&side=0";
        try
        {
            using var response = await http.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode) throw new SourceException(SourceErrors.Unreachable);
            return Parse(await response.Content.ReadAsStringAsync(ct));
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            throw new SourceException(SourceErrors.Unreachable);
        }
    }

    /// <summary>Reads Kartverket's answer; addresses without a street (matrikkel addresses) are left out.</summary>
    /// <param name="json">The answer.</param>
    /// <returns>The addresses.</returns>
    public static IReadOnlyList<Address> Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("adresser", out var list)) return [];
        var result = new List<Address>();
        foreach (var a in list.EnumerateArray())
        {
            var street = Text(a, "adressenavn");
            var municipality = Text(a, "kommunenummer");
            if (street is null || municipality is null || !a.TryGetProperty("adressekode", out var code) || code.ValueKind != JsonValueKind.Number
                || !a.TryGetProperty("nummer", out var number) || number.ValueKind != JsonValueKind.Number) continue;
            result.Add(new Address(Text(a, "adressetekst") ?? street, $"{Text(a, "postnummer")} {Text(a, "poststed")}".Trim(), municipality, street,
                code.GetInt32(), number.GetInt32()));
        }
        return result;
    }

    private static string? Text(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(v.GetString()) ? v.GetString() : null;
}
