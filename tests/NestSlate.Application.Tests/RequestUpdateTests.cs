using NestSlate.Application.Abstractions;
using NestSlate.Application.Platform;
using NestSlate.Domain.Common;

namespace NestSlate.Application.Tests;

/// <summary>A site administrator can only ask a running, idle updater to install the very release Admin showed.</summary>
public class RequestUpdateTests
{
    private static readonly Guid Admin = Guid.NewGuid();

    [Fact]
    public async Task Installs_the_release_that_was_shown()
    {
        var channel = new FakeChannel(Status("1.1.0"));
        await new RequestUpdateHandler(channel).Handle(new RequestUpdate(true, "1.1.0", "1.0.0", Admin), CancellationToken.None);
        Assert.Equal("install 1.1.0", channel.Requested);
    }

    [Theory]
    [InlineData("1.2.0", "update.not_available")]
    [InlineData(null, "update.not_available")]
    public async Task Refuses_another_release(string? version, string code)
    {
        var channel = new FakeChannel(Status("1.1.0"));
        var e = await Assert.ThrowsAsync<DomainException>(() =>
            new RequestUpdateHandler(channel).Handle(new RequestUpdate(true, version, "1.0.0", Admin), CancellationToken.None));
        Assert.Equal(code, e.Code);
        Assert.Null(channel.Requested);
    }

    [Fact]
    public async Task Refuses_without_an_updater_or_while_one_runs()
    {
        var gone = new FakeChannel(Status("1.1.0") with { UpdaterRunning = false });
        var busy = new FakeChannel(Status("1.1.0") with { Phase = "Installing" });
        var check = new RequestUpdate(false, null, "1.0.0", Admin);
        Assert.Equal("update.no_updater", (await Assert.ThrowsAsync<DomainException>(() => new RequestUpdateHandler(gone).Handle(check, default))).Code);
        Assert.Equal("update.busy", (await Assert.ThrowsAsync<DomainException>(() => new RequestUpdateHandler(busy).Handle(check, default))).Code);
    }

    private static UpdateView Status(string latest) => new("1.0.0", latest, true, null, null, "Idle", null, true, "windows-iis");

    private sealed class FakeChannel(UpdateView view) : IUpdateChannel
    {
        public string? Requested { get; private set; }

        public UpdateView Status(string running) => view;

        public void RequestCheck(Guid actorId) => Requested = "check";

        public void RequestInstall(string version, Guid actorId) => Requested = $"install {version}";
    }
}
