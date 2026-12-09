using NestSlate.Domain.Common;
using NestSlate.Domain.Pairing;

namespace NestSlate.Domain.Tests;

/// <summary>A pairing request lives five minutes and can be approved once.</summary>
public class PairingSessionTests
{
    private static readonly DateTime Now = new(2026, 12, 9, 7, 42, 0, DateTimeKind.Utc);

    private static PairingSession NewSession() => new(Guid.CreateVersion7(), new byte[32], new byte[32], "Chrome on Android", Now);

    [Fact]
    public void Approve_records_device_and_approver()
    {
        var session = NewSession();
        var device = Guid.CreateVersion7();
        var member = Guid.NewGuid();

        session.Approve(device, member, Now.AddMinutes(1));

        Assert.Equal(device, session.DeviceId);
        Assert.Equal(member, session.ApprovedBy);
        Assert.Equal("pairing.used", session.Problem(Now.AddMinutes(2)));
    }

    [Fact]
    public void Second_approval_fails()
    {
        var session = NewSession();
        session.Approve(Guid.CreateVersion7(), Guid.NewGuid(), Now);

        var e = Assert.Throws<DomainException>(() => session.Approve(Guid.CreateVersion7(), Guid.NewGuid(), Now));
        Assert.Equal("pairing.used", e.Code);
    }

    [Fact]
    public void Code_expires_after_five_minutes()
    {
        var session = NewSession();
        Assert.Null(session.Problem(Now.AddMinutes(4)));

        var e = Assert.Throws<DomainException>(() => session.Approve(Guid.CreateVersion7(), Guid.NewGuid(), Now.AddMinutes(5)));
        Assert.Equal("pairing.expired", e.Code);
    }

    [Fact]
    public void Device_info_is_trimmed_to_fit()
    {
        var session = new PairingSession(Guid.CreateVersion7(), new byte[32], new byte[32], new string('x', 500), Now);
        Assert.Equal(200, session.DeviceInfo.Length);
    }
}
