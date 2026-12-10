using System.Text.Json;

namespace NestSlate.Sources.Tests;

/// <summary>Norkart's calendar becomes the same pickups as an ICS waste calendar; Kartverket's addresses become choices.</summary>
public class MinRenovasjonTests
{
    private const string Fractions = """
        [{"Id":1,"Navn":"Restavfall","Ikon":"x"},{"Id":2,"Navn":"Papir","Ikon":"y"},{"Id":7,"Navn":"Glass og metall"}]
        """;

    [Fact]
    public void Pickups_are_named_sorted_and_limited_to_coming_dates()
    {
        const string calendar = """
            [{"FraksjonId":2,"Tommedatoer":["2026-12-18T00:00:00","2026-12-01T00:00:00"]},
             {"FraksjonId":1,"Tommedatoer":["2026-12-14T00:00:00","2027-06-01T00:00:00"]},
             {"FraksjonId":99,"Tommedatoer":["2026-12-15T00:00:00"]}]
            """;
        using var json = JsonDocument.Parse(MinRenovasjon.Summarize(calendar, Fractions, new DateOnly(2026, 12, 10)));
        var pickups = json.RootElement.GetProperty("pickups").EnumerateArray()
            .Select(p => $"{p.GetProperty("date").GetString()} {p.GetProperty("title").GetString()}").ToList();

        Assert.Equal(["2026-12-14 Restavfall", "2026-12-18 Papir"], pickups);
    }

    [Fact]
    public void An_unknown_address_is_not_found() =>
        Assert.Equal(SourceErrors.NotFound, Assert.Throws<SourceException>(() => MinRenovasjon.Summarize("false", Fractions, new DateOnly(2026, 12, 10))).Code);

    [Fact]
    public void Addresses_carry_what_Min_Renovasjon_needs()
    {
        const string answer = """
            {"adresser":[
              {"adressetekst":"Storgata 12B","adressenavn":"Storgata","adressekode":1234,"nummer":12,"bokstav":"B",
               "kommunenummer":"3803","postnummer":"3181","poststed":"HORTEN"},
              {"adressetekst":"Gnr 1 bnr 2","adressenavn":null,"adressekode":0,"nummer":null,"kommunenummer":"3803"}]}
            """;
        var address = Assert.Single(AddressSearch.Parse(answer));
        Assert.Equal(new Address("Storgata 12B", "3181 HORTEN", "3803", "Storgata", 1234, 12), address);
    }
}
