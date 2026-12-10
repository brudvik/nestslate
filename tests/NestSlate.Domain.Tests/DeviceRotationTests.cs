using NestSlate.Domain.Common;
using NestSlate.Domain.Devices;

namespace NestSlate.Domain.Tests;

/// <summary>A display takes turns between its main board and up to four more, and survives a board being deleted.</summary>
public class DeviceRotationTests
{
    private static readonly Guid Main = Guid.NewGuid(), A = Guid.NewGuid(), B = Guid.NewGuid();

    private static Device Display(Guid? board = null) =>
        new(Guid.NewGuid(), Guid.NewGuid(), board ?? Main, "Gang", new byte[32], Guid.NewGuid(), DateTime.UtcNow);

    [Fact]
    public void The_main_board_and_repeats_are_left_out()
    {
        var d = Display();
        d.SetRotation([A, Main, A, B], 30);
        Assert.Equal([A, B], d.Rotation);
        Assert.Equal(30, d.RotationSeconds);
        Assert.True(d.Shows(B) && d.Shows(Main));
    }

    [Fact]
    public void Limits_hold()
    {
        var d = Display();
        Assert.Equal("device.rotation_too_long",
            Assert.Throws<DomainException>(() => d.SetRotation(Enumerable.Range(0, 5).Select(_ => Guid.NewGuid()), 60)).Code);
        Assert.Equal("device.rotation_interval_invalid", Assert.Throws<DomainException>(() => d.SetRotation([A], 5)).Code);
        Assert.Equal("device.rotation_interval_invalid", Assert.Throws<DomainException>(() => d.SetRotation([A], 3601)).Code);
        var none = Display();
        none.Show(null);
        Assert.Equal("device.rotation_needs_board", Assert.Throws<DomainException>(() => none.SetRotation([A], 60)).Code);
    }

    [Fact]
    public void Choosing_a_board_keeps_the_rest_of_the_rotation()
    {
        var d = Display();
        d.SetRotation([A, B], 60);
        d.Show(A);
        Assert.Equal([B], d.Rotation);
        d.Show(null);
        Assert.Empty(d.Rotation);
    }

    [Fact]
    public void A_deleted_main_board_hands_over_to_the_next()
    {
        var d = Display();
        d.SetRotation([A, B], 60);
        d.Forget(Main);
        Assert.Equal(A, d.DashboardId);
        Assert.Equal([B], d.Rotation);
        d.Forget(B);
        Assert.Empty(d.Rotation);
        d.Forget(A);
        Assert.Null(d.DashboardId);
    }
}
