using NestSlate.Domain.Lists;

namespace NestSlate.Domain.Tests;

/// <summary>A star week starts on Monday at midnight in the family's time zone.</summary>
public sealed class StarAwardTests
{
    private static readonly TimeZoneInfo Oslo = TimeZoneInfo.FindSystemTimeZoneById("Europe/Oslo");

    [Theory]
    [InlineData("2026-12-10T22:40:00Z", "2026-12-06T23:00:00Z")] // Thursday evening → Monday 7 Dec, 00:00 in Oslo
    [InlineData("2026-12-06T23:30:00Z", "2026-12-06T23:00:00Z")] // Monday 00:30 in Oslo, still Sunday in UTC
    [InlineData("2026-12-06T22:30:00Z", "2026-11-29T23:00:00Z")] // Sunday 23:30 in Oslo belongs to the week before
    public void Week_starts_on_Monday_in_the_family_zone(string now, string start) =>
        Assert.Equal(DateTime.Parse(start, null, System.Globalization.DateTimeStyles.AdjustToUniversal),
            StarAward.WeekStartUtc(DateTime.Parse(now, null, System.Globalization.DateTimeStyles.AdjustToUniversal), Oslo));
}
