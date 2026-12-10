using NestSlate.Domain.Common;
using NestSlate.Domain.Occasions;

namespace NestSlate.Domain.Tests;

/// <summary>Birthdays are a day of the year with an optional birth year; countdowns a real date in a sensible range.</summary>
public class OccasionTests
{
    private static readonly DateTime Now = new(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);

    private static Occasion New(OccasionKind kind, int month, int day, int? year, string name = "Emma") =>
        new(Guid.NewGuid(), Guid.NewGuid(), kind, name, month, day, year, Guid.NewGuid(), Now);

    [Fact]
    public void Accepts_real_days()
    {
        Assert.Equal("Emma", New(OccasionKind.Birthday, 12, 13, 2016, " Emma ").Name);
        Assert.Null(New(OccasionKind.Birthday, 2, 29, null).Year);
        Assert.Equal(2027, New(OccasionKind.Countdown, 7, 1, 2027).Year);
    }

    [Theory]
    [InlineData(OccasionKind.Birthday, 2, 30, null)]
    [InlineData(OccasionKind.Birthday, 2, 29, 2023)]
    [InlineData(OccasionKind.Birthday, 13, 1, null)]
    [InlineData(OccasionKind.Birthday, 1, 1, 2027)]
    [InlineData(OccasionKind.Countdown, 1, 1, null)]
    [InlineData(OccasionKind.Countdown, 1, 1, 2040)]
    [InlineData(OccasionKind.Countdown, 2, 29, 2027)]
    public void Refuses_impossible_dates(OccasionKind kind, int month, int day, int? year) =>
        Assert.Equal("occasion.invalid_date", Assert.Throws<DomainException>(() => New(kind, month, day, year)).Code);

    [Fact]
    public void Needs_a_name_and_a_kind()
    {
        Assert.Equal("occasion.name_required", Assert.Throws<DomainException>(() => New(OccasionKind.Birthday, 1, 1, null, " ")).Code);
        Assert.Equal("occasion.invalid_kind", Assert.Throws<DomainException>(() => New((OccasionKind)5, 1, 1, null)).Code);
    }
}
