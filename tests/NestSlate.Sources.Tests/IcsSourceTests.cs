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
