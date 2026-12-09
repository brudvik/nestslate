using System.Net;
using System.Text.Json;

namespace NestSlate.Sources.Tests;

/// <summary>MET's forecast becomes now, six hours and three days; the address guard refuses this machine.</summary>
public class MetForecastTests
{
    private static readonly TimeZoneInfo Oslo = TimeZoneInfo.FindSystemTimeZoneById("Europe/Oslo");

    private static string Met(DateTime start, int hours)
    {
        var series = Enumerable.Range(0, hours).Select(h => new
        {
            time = start.AddHours(h).ToString("yyyy-MM-dd'T'HH:mm:ss'Z'"),
            data = new
            {
                instant = new { details = new { air_temperature = -2.0 + h * 0.5, wind_speed = 3.0 } },
                next_1_hours = new { summary = new { symbol_code = h % 2 == 0 ? "cloudy" : "lightsnow" }, details = new { precipitation_amount = 0.2 } },
                next_6_hours = new { summary = new { symbol_code = "partlycloudy_day" } },
            },
        });
        return JsonSerializer.Serialize(new { properties = new { timeseries = series } });
    }

    [Fact]
    public void Summarizes_now_hours_and_days()
    {
        var now = new DateTime(2026, 12, 9, 7, 0, 0, DateTimeKind.Utc);
        using var doc = JsonDocument.Parse(MetForecast.Summarize(Met(now, 96), now, Oslo));
        var root = doc.RootElement;

        Assert.Equal(-2.0, root.GetProperty("now").GetProperty("temperature").GetDouble());
        Assert.Equal("cloudy", root.GetProperty("now").GetProperty("symbol").GetString());
        Assert.Equal(6, root.GetProperty("hours").GetArrayLength());
        var days = root.GetProperty("days");
        Assert.Equal(3, days.GetArrayLength());
        Assert.Equal("2026-12-10", days[0].GetProperty("date").GetString());
        Assert.True(days[0].GetProperty("max").GetDouble() > days[0].GetProperty("min").GetDouble());
    }

    [Fact]
    public void User_agent_names_the_app_and_contact() =>
        Assert.Equal("NestSlate/1.0 (drift@example.no)", MetWeatherSource.UserAgent("drift@example.no"));

    [Theory]
    [InlineData("127.0.0.1", false)]
    [InlineData("169.254.169.254", false)]
    [InlineData("0.0.0.0", false)]
    [InlineData("::1", false)]
    [InlineData("fe80::1", false)]
    [InlineData("224.0.0.1", false)]
    [InlineData("192.168.1.20", true)]
    [InlineData("10.0.0.5", true)]
    [InlineData("151.101.1.140", true)]
    public void Address_guard(string address, bool allowed) => Assert.Equal(allowed, SafeHttp.IsAllowed(IPAddress.Parse(address)));
}
