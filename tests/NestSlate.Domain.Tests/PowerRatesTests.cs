using NestSlate.Domain.Common;
using NestSlate.Domain.Platform;

namespace NestSlate.Domain.Tests;

/// <summary>The site administrator keeps the rates for strømstøtte and Norgespris; typos are refused.</summary>
public class PowerRatesTests
{
    private static readonly DateTime Now = new(2026, 12, 10, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void New_settings_start_with_the_rates_for_2026_and_can_be_changed()
    {
        var settings = new SourceSettings(null, null, Guid.NewGuid(), Now);
        Assert.Equal((0.77m, 90, 0.40m), (settings.SupportThresholdNok, settings.SupportPercent, settings.NorgesprisNok));

        settings.SetPowerRates(0.8123456m, 85, 0.45m, Guid.NewGuid(), Now.AddDays(30));
        Assert.Equal((0.8123m, 85, 0.45m), (settings.SupportThresholdNok, settings.SupportPercent, settings.NorgesprisNok));
    }

    [Theory]
    [InlineData(-0.01, 90, 0.4)]
    [InlineData(0.77, 101, 0.4)]
    [InlineData(0.77, 90, 10.5)]
    public void Rates_out_of_range_are_refused(double threshold, int percent, double norgespris)
    {
        var settings = new SourceSettings(null, null, Guid.NewGuid(), Now);
        var e = Assert.Throws<DomainException>(() => settings.SetPowerRates((decimal)threshold, percent, (decimal)norgespris, Guid.NewGuid(), Now));
        Assert.Equal("sources.power_rates_invalid", e.Code);
    }
}
