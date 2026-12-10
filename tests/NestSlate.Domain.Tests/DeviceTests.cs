using NestSlate.Domain.Devices;

namespace NestSlate.Domain.Tests;

public class DeviceTests
{
    private static readonly DateTime Now = new(2026, 12, 9, 7, 42, 0, DateTimeKind.Utc);

    private static Device NewDevice() => new(Guid.CreateVersion7(), Guid.NewGuid(), null, "Gang 1. etg", new byte[32], Guid.NewGuid(), Now);

    [Fact]
    public void Revoke_marks_device_inactive_and_raises_event()
    {
        var device = NewDevice();
        var admin = Guid.NewGuid();

        device.Revoke(admin, Now.AddMinutes(5));

        Assert.False(device.IsActive);
        Assert.Equal(admin, device.RevokedBy);
        var evt = Assert.IsType<DeviceRevoked>(Assert.Single(device.DomainEvents));
        Assert.Equal(device.Id, evt.DeviceId);
    }

    [Fact]
    public void A_token_is_due_after_thirty_days_and_a_new_one_takes_over_when_used()
    {
        var device = NewDevice();
        Assert.False(device.TokenDue(Now.AddDays(29)));
        Assert.True(device.TokenDue(Now.AddDays(30)));

        var fresh = Enumerable.Repeat((byte)7, 32).ToArray();
        device.OfferToken(fresh);
        Assert.False(device.UseToken(new byte[32], Now.AddDays(30)));
        Assert.True(device.UseToken(fresh, Now.AddDays(30)));
        Assert.Equal(fresh, device.TokenHash);
        Assert.Null(device.PendingTokenHash);
        Assert.False(device.TokenDue(Now.AddDays(31)));

        device.OfferToken(new byte[32]);
        device.Revoke(Guid.NewGuid(), Now.AddDays(32));
        Assert.Null(device.PendingTokenHash);
        Assert.False(device.TokenDue(Now.AddDays(90)));
    }

    [Fact]
    public void Revoke_twice_is_a_no_op()
    {
        var device = NewDevice();
        device.Revoke(Guid.NewGuid(), Now);
        device.Revoke(Guid.NewGuid(), Now.AddHours(1));

        Assert.Single(device.DomainEvents);
        Assert.Equal(Now, device.RevokedAtUtc);
    }

    [Fact]
    public void Token_hash_must_be_sha256()
    {
        Assert.Throws<ArgumentException>(() => new Device(Guid.CreateVersion7(), Guid.NewGuid(), null, "Kjøkken", new byte[16], Guid.NewGuid(), Now));
    }

    [Theory]
    [InlineData("  ", "device.name_required")]
    [InlineData("Et altfor langt navn på en skjerm som henger i gangen i andre etasje ved siden av trappa", "device.name_too_long")]
    public void Name_is_required_and_short(string name, string code)
    {
        var e = Assert.Throws<NestSlate.Domain.Common.DomainException>(() => new Device(Guid.CreateVersion7(), Guid.NewGuid(), null, name, new byte[32], Guid.NewGuid(), Now));
        Assert.Equal(code, e.Code);
    }

    [Fact]
    public void Configure_sets_and_clears_own_language_and_time_zone()
    {
        var device = NewDevice();
        device.Configure(" Hytta ", "en", "Europe/Madrid");
        Assert.Equal(("Hytta", "en", "Europe/Madrid"), (device.Name, device.Locale, device.TimeZone));
        device.Configure("Hytta", "", null);
        Assert.Equal((null, null), (device.Locale, device.TimeZone));
    }

    [Theory]
    [InlineData("", "nb", null, "device.name_required")]
    [InlineData("Gang", "de", null, "device.invalid_locale")]
    [InlineData("Gang", null, "Mars/Olympus", "device.invalid_time_zone")]
    [InlineData("Gang", null, "W. Europe Standard Time", "device.invalid_time_zone")]
    public void Configure_refuses_bad_values(string name, string? locale, string? zone, string code)
    {
        var e = Assert.Throws<NestSlate.Domain.Common.DomainException>(() => NewDevice().Configure(name, locale, zone));
        Assert.Equal(code, e.Code);
    }

    [Fact]
    public void Night_runs_between_two_times_and_is_off_by_default()
    {
        var device = NewDevice();
        Assert.Equal((NightMode.Off, 22 * 60, 6 * 60), (device.Night, device.NightStartMinute, device.NightEndMinute));

        device.SetNight(NightMode.Clock, 23 * 60, 7 * 60);
        Assert.Equal((NightMode.Clock, 23 * 60, 7 * 60), (device.Night, device.NightStartMinute, device.NightEndMinute));

        foreach (var (mode, start, end) in new[] { (NightMode.Dim, 60, 60), (NightMode.Dim, -1, 60), (NightMode.Dim, 0, 24 * 60), ((NightMode)9, 0, 60) })
        {
            var e = Assert.Throws<NestSlate.Domain.Common.DomainException>(() => device.SetNight(mode, start, end));
            Assert.Equal("device.invalid_night", e.Code);
        }
    }
}
