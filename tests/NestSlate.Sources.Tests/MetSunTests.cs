namespace NestSlate.Sources.Tests;

/// <summary>MET's sun answer gives today's sunrise and sunset in UTC, or polar night and midnight sun.</summary>
public class MetSunTests
{
    [Fact]
    public void Reads_sunrise_and_sunset_in_utc()
    {
        var sun = MetSun.Read("""{"properties":{"sunrise":{"time":"2026-12-10T09:05+01:00"},"sunset":{"time":"2026-12-10T15:21+01:00"},"solarnoon":{"disc_centre_elevation":7.4}}}""");
        Assert.Equal("2026-12-10T08:05:00Z", sun!["rise"]!.GetValue<string>());
        Assert.Equal("2026-12-10T14:21:00Z", sun["set"]!.GetValue<string>());
    }

    [Fact]
    public void Tells_polar_night_from_midnight_sun()
    {
        Assert.Equal("night", MetSun.Read("""{"properties":{"sunrise":{"time":null},"sunset":{"time":null},"solarnoon":{"disc_centre_elevation":-2.1}}}""")!["polar"]!.GetValue<string>());
        Assert.Equal("day", MetSun.Read("""{"properties":{"sunrise":null,"sunset":null,"solarnoon":{"disc_centre_elevation":30}}}""")!["polar"]!.GetValue<string>());
        Assert.Null(MetSun.Read("not json"));
    }

    [Fact]
    public void Asks_for_the_local_day_with_its_offset()
    {
        var url = MetSun.Url(59.41556, 10.48425, new DateOnly(2026, 12, 10), TimeSpan.FromHours(1));
        Assert.Equal("https://api.met.no/weatherapi/sunrise/3.0/sun?lat=59.42&lon=10.48&date=2026-12-10&offset=+01:00", url);
        Assert.EndsWith("offset=-03:30", MetSun.Url(0, 0, new DateOnly(2026, 1, 1), TimeSpan.FromMinutes(-210)));
    }
}
