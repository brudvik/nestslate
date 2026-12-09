using System.Net;
using NestSlate.Infrastructure.Identity;

namespace NestSlate.IntegrationTests;

/// <summary>
/// When first-run setup asks for the code: never from the local network during the first hour, always from the
/// internet, after the window, behind an untrusted proxy, or when the operator requires it.
/// </summary>
public sealed class SetupAccessTests
{
    private static readonly DateTime Started = new(2026, 12, 9, 8, 0, 0, DateTimeKind.Utc);
    private static readonly SetupOptions Defaults = new();

    /// <summary>This machine and private networks count as local; public and carrier-grade NAT addresses do not.</summary>
    [Theory]
    [InlineData("127.0.0.1", true)]
    [InlineData("::1", true)]
    [InlineData("10.1.2.3", true)]
    [InlineData("172.16.0.1", true)]
    [InlineData("172.31.255.255", true)]
    [InlineData("192.168.1.20", true)]
    [InlineData("::ffff:192.168.1.20", true)]
    [InlineData("fd12:3456::1", true)]
    [InlineData("fe80::1", true)]
    [InlineData("172.32.0.1", false)]
    [InlineData("100.64.0.1", false)]
    [InlineData("8.8.8.8", false)]
    [InlineData("2001:4860:4860::8888", false)]
    public void Recognises_local_networks(string address, bool local) =>
        Assert.Equal(local, SetupAccess.IsLocalNetwork(IPAddress.Parse(address)));

    /// <summary>From the home network during the first hour, no code is needed.</summary>
    [Fact]
    public void Local_network_in_the_window_needs_no_code() =>
        Assert.False(Required(Defaults, minutes: 30, "192.168.1.20"));

    /// <summary>From the internet the code is always needed.</summary>
    [Fact]
    public void Internet_needs_the_code() => Assert.True(Required(Defaults, minutes: 1, "8.8.8.8"));

    /// <summary>After the window even the local network needs the code (or a restart).</summary>
    [Fact]
    public void After_the_window_the_code_is_needed() => Assert.True(Required(Defaults, minutes: 61, "127.0.0.1"));

    /// <summary>A request through an untrusted proxy looks local but is not trusted.</summary>
    [Fact]
    public void Untrusted_proxy_needs_the_code() =>
        Assert.True(SetupAccess.CodeRequired(Defaults, Started, Started.AddMinutes(1), IPAddress.Loopback, untrustedForwarding: true));

    /// <summary>The operator can always require the code.</summary>
    [Fact]
    public void RequireCode_setting_wins() =>
        Assert.True(Required(new SetupOptions { RequireCode = true }, minutes: 1, "127.0.0.1"));

    /// <summary>An unknown client address is not trusted.</summary>
    [Fact]
    public void Unknown_address_needs_the_code() =>
        Assert.True(SetupAccess.CodeRequired(Defaults, Started, Started.AddMinutes(1), remote: null, untrustedForwarding: false));

    private static bool Required(SetupOptions options, int minutes, string address) =>
        SetupAccess.CodeRequired(options, Started, Started.AddMinutes(minutes), IPAddress.Parse(address), untrustedForwarding: false);
}
