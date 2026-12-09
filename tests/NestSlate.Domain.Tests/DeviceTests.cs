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
}
