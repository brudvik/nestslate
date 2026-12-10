using System.Globalization;
using NestSlate.Domain.Common;

namespace NestSlate.Domain.Sources;

/// <summary>
/// An address in Min Renovasjon, Norkart's waste calendar used by about 200 municipalities. It is stored as the link
/// to the address's calendar in Norkart's API, so it lives beside ICS links as an ordinary waste source; the key that
/// call needs is the site administrator's and is added only when fetching.
/// </summary>
/// <param name="Municipality">Kommunenummer, four digits (for example <c>3803</c>).</param>
/// <param name="StreetName">Gatenavn, as Kartverket's address register spells it.</param>
/// <param name="StreetCode">Gatekode (adressekode in the address register).</param>
/// <param name="HouseNumber">Husnummer, without letter.</param>
public sealed record WasteAddress(string Municipality, string StreetName, int StreetCode, int HouseNumber)
{
    /// <summary>Norkart's host for Min Renovasjon; a waste source on this host is fetched with the key.</summary>
    public const string Host = "komteksky.norkart.no";

    /// <summary>The API's base, ending in a slash; calendar and fraction lists are below it.</summary>
    public const string ApiBase = "https://" + Host + "/MinRenovasjon.Api/api/";

    /// <summary>Checks the parts and makes the address.</summary>
    /// <param name="municipality">Kommunenummer.</param>
    /// <param name="streetName">Gatenavn.</param>
    /// <param name="streetCode">Gatekode.</param>
    /// <param name="houseNumber">Husnummer.</param>
    /// <returns>The address.</returns>
    /// <exception cref="DomainException"><c>source.address_invalid</c>.</exception>
    public static WasteAddress Create(string? municipality, string? streetName, int streetCode, int houseNumber)
    {
        var m = (municipality ?? "").Trim();
        var street = (streetName ?? "").Trim();
        if (m.Length != 4 || !m.All(char.IsAsciiDigit) || street.Length is 0 or > 100 || streetCode is < 1 or > 99999
            || houseNumber is < 0 or > 99999)
            throw new DomainException("source.address_invalid");
        return new WasteAddress(m, street, streetCode, houseNumber);
    }

    /// <summary>The address's calendar in Norkart's API.</summary>
    public Uri CalendarUrl => new(string.Create(CultureInfo.InvariantCulture,
        $"{ApiBase}tommekalender/?kommunenr={Municipality}&gatenavn={Uri.EscapeDataString(StreetName)}&gatekode={StreetCode}&husnr={HouseNumber}"));

    /// <summary>Reads an address back from its calendar link.</summary>
    /// <param name="url">A stored source link.</param>
    /// <returns>The address, or <c>null</c> when the link is not a Min Renovasjon calendar.</returns>
    public static WasteAddress? FromUrl(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Host != Host || !url.StartsWith(ApiBase + "tommekalender/", StringComparison.Ordinal))
            return null;
        var query = uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(p => p.Split('=', 2)).Where(p => p.Length == 2)
            .ToDictionary(p => p[0], p => Uri.UnescapeDataString(p[1]));
        try
        {
            return Create(query.GetValueOrDefault("kommunenr"), query.GetValueOrDefault("gatenavn"),
                int.Parse(query.GetValueOrDefault("gatekode") ?? "", CultureInfo.InvariantCulture),
                int.Parse(query.GetValueOrDefault("husnr") ?? "", CultureInfo.InvariantCulture));
        }
        catch (Exception e) when (e is FormatException or DomainException)
        {
            return null;
        }
    }
}
