namespace NestSlate.Sources.Tests;

/// <summary>The real fetcher refuses links that point at this machine, even through a host name.</summary>
public class IcsSourceTests
{
    [Theory]
    [InlineData("http://127.0.0.1:9/calendar.ics")]
    [InlineData("http://localhost:9/calendar.ics")]
    [InlineData("http://169.254.169.254/latest/meta-data")]
    public async Task Links_to_this_machine_are_refused(string url)
    {
        using var http = new HttpClient(SafeHttp.CreateHandler());
        var source = new IcsSource(http);
        var e = await Assert.ThrowsAsync<SourceException>(() =>
            source.FetchAsync(url, waste: false, DateTime.UtcNow, TimeZoneInfo.Utc, CancellationToken.None));
        Assert.Equal(SourceErrors.ForbiddenAddress, e.Code);
    }
}

/// <summary>Kartverket's answer becomes places with name, municipality and position.</summary>
public class PlaceSearchTests
{
    [Fact]
    public void Parses_places()
    {
        const string json = """
            {"metadata":{},"navn":[
              {"kommuner":[{"kommunenavn":"Horten"}],"navneobjekttype":"By","representasjonspunkt":{"nord":59.41556,"øst":10.48425},"skrivemåte":"Horten"},
              {"navneobjekttype":"Gard","skrivemåte":"Uten posisjon"}
            ]}
            """;
        var place = Assert.Single(PlaceSearch.Parse(json));
        Assert.Equal(new Place("Horten", "Horten", "By", 59.41556, 10.48425), place);
    }
}

/// <summary>Power prices and Entur departures become the widgets' data.</summary>
public class PowerAndTransitTests
{
    [Fact]
    public void Parses_power_prices_to_utc()
    {
        var prices = PowerPriceSource.Parse("""
            [{"NOK_per_kWh":2.15127,"EUR_per_kWh":0.2,"EXR":10.7,"time_start":"2026-12-09T00:00:00+01:00","time_end":"2026-12-09T01:00:00+01:00"}]
            """);
        Assert.Equal(new PowerPrice("2026-12-08T23:00:00Z", "2026-12-09T00:00:00Z", 2.15127), Assert.Single(prices));
    }

    [Fact]
    public void Summarizes_departures_sorted_by_expected_time()
    {
        const string json = """
            {"data":{"stopPlace":{"name":"Jernbanetorget","estimatedCalls":[
              {"aimedDepartureTime":"2026-12-09T22:33:00+01:00","expectedDepartureTime":"2026-12-09T22:36:11+01:00","realtime":true,"cancellation":false,
               "destinationDisplay":{"frontText":"Helsfyr"},"quay":{"publicCode":"D"},"serviceJourney":{"line":{"publicCode":"37","transportMode":"bus"}}},
              {"aimedDepartureTime":"2026-12-09T22:35:00+01:00","expectedDepartureTime":"2026-12-09T22:35:00+01:00","realtime":false,"cancellation":true,
               "destinationDisplay":{"frontText":"Ski"},"quay":null,"serviceJourney":{"line":{"publicCode":"L2","transportMode":"rail"}}}
            ]}}}
            """;
        using var doc = System.Text.Json.JsonDocument.Parse(Entur.SummarizeDepartures(json));
        Assert.Equal("Jernbanetorget", doc.RootElement.GetProperty("stop").GetString());
        var first = doc.RootElement.GetProperty("departures")[0];
        Assert.Equal(("L2", "2026-12-09T21:35:00Z", true), (first.GetProperty("line").GetString(), first.GetProperty("expected").GetString(), first.GetProperty("cancelled").GetBoolean()));
    }

    [Fact]
    public void Unknown_stop_is_not_found()
    {
        var e = Assert.Throws<SourceException>(() => Entur.SummarizeDepartures("""{"data":{"stopPlace":null}}"""));
        Assert.Equal(SourceErrors.NotFound, e.Code);
    }

    [Fact]
    public void Parses_stops_and_skips_non_stops()
    {
        var stops = Entur.ParseStops("""
            {"features":[{"properties":{"id":"NSR:StopPlace:64546","name":"Horten stasjon","locality":"Horten","category":["railStation"]}},
                         {"properties":{"id":"KVE:Address:1","name":"Storgata 1"}}]}
            """);
        var stop = Assert.Single(stops);
        Assert.Equal(("NSR:StopPlace:64546", "Horten stasjon", "Horten"), (stop.Id, stop.Name, stop.Locality));
    }
}
