using NestSlate.Domain.Devices;

namespace NestSlate.Domain.Tests;

public class DeviceTests
{
    private static readonly DateTime Now = new(2026, 12, 9, 7, 42, 0, DateTimeKind.Utc);

    private static Device NewDevice() => new(Guid.NewGuid(), Guid.NewGuid(), "Gang 1. etg", new byte[32], Guid.NewGuid(), Now);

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
        Assert.Throws<ArgumentException>(() => new Device(Guid.NewGuid(), Guid.NewGuid(), "Kjøkken", new byte[16], Guid.NewGuid(), Now));
    }
}
