using System.Text.Json.Nodes;
using NestSlate.Sources;

namespace NestSlate.Sources.Tests;

/// <summary>Warnings: land only, in force, the most serious first; air quality: classes for now and the worst hour.</summary>
public sealed class MetAlertsTests
{
    private static readonly DateTime Now = new(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);

    private static JsonObject Alert(string domain, string color, string @event, string ends) => new()
    {
        ["properties"] = new JsonObject
        {
            ["geographicDomain"] = domain, ["riskMatrixColor"] = color, ["event"] = @event, ["eventEndingTime"] = ends, ["status"] = "Actual",
        },
    };

    [Fact]
    public void Keeps_land_warnings_in_force_most_serious_first()
    {
        var json = new JsonObject
        {
            ["features"] = new JsonArray(
                Alert("land", "Yellow", "wind", "2026-12-11T05:00:00+00:00"),
                Alert("marine", "Red", "gale", "2026-12-11T05:00:00+00:00"),
                Alert("land", "Orange", "snow", "2026-12-12T00:00:00+00:00"),
                Alert("land", "Yellow", "icing", "2026-12-10T06:00:00+00:00")),
        }.ToJsonString();

        var alerts = MetAlerts.Read(json, Now);

        Assert.Equal(2, alerts.Count);
        Assert.Equal("snow", (string?)alerts[0]!["event"]);
        Assert.Equal("orange", (string?)alerts[0]!["color"]);
        Assert.Equal("wind", (string?)alerts[1]!["event"]);
        Assert.Equal("2026-12-11T05:00:00Z", (string?)alerts[1]!["endsUtc"]);
    }

    [Fact]
    public void No_features_gives_no_warnings() => Assert.Empty(MetAlerts.Read("""{"features":[]}""", Now));

    [Theory]
    [InlineData(1.2, "low")]
    [InlineData(2.5, "moderate")]
    [InlineData(3.1, "high")]
    [InlineData(4.4, "veryHigh")]
    public void Index_maps_to_class(double aqi, string level) => Assert.Equal(level, MetAirQuality.Level(aqi));

    [Fact]
    public void Air_quality_reads_now_and_the_worst_hour_ahead()
    {
        static JsonObject Hour(string at, double aqi) => new()
        {
            ["from"] = at, ["to"] = at, ["variables"] = new JsonObject { ["AQI"] = new JsonObject { ["value"] = aqi } },
        };
        var json = new JsonObject
        {
            ["data"] = new JsonObject
            {
                ["time"] = new JsonArray(Hour("2026-12-10T10:00:00Z", 4.5), Hour("2026-12-10T12:00:00Z", 1.5),
                    Hour("2026-12-10T17:00:00Z", 2.6), Hour("2026-12-11T06:00:00Z", 4.9)),
            },
        }.ToJsonString();

        var air = MetAirQuality.Read(json, Now)!;

        Assert.Equal("low", (string?)air["now"]);
        Assert.Equal("moderate", (string?)air["peak"]);
        Assert.Equal("2026-12-10T17:00:00Z", (string?)air["peakUtc"]);
    }

    [Fact]
    public void Air_quality_without_hours_is_null() => Assert.Null(MetAirQuality.Read("""{"data":{"time":[]}}""", Now));

    [Fact]
    public void Air_quality_ignores_a_missing_index() =>
        Assert.IsType<JsonObject>(MetAirQuality.Read("""{"data":{"time":[{"from":"2026-12-10T12:00:00Z","variables":{"AQI":{"value":1}}},{"from":"2026-12-10T13:00:00Z","variables":{}}]}}""", Now));
}
