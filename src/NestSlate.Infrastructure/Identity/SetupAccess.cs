using System.Net;
using System.Net.Sockets;

namespace NestSlate.Infrastructure.Identity;

/// <summary>Settings for first-run setup (<c>Setup:*</c> in configuration).</summary>
public sealed class SetupOptions
{
    /// <summary>Always ask for the setup code, also from the local network. For installations that face the internet from the start.</summary>
    public bool RequireCode { get; set; }

    /// <summary>How long after start-up setup is open without a code from the local network. Default one hour.</summary>
    public int OpenWindowMinutes { get; set; } = 60;

    /// <summary>Where the setup code is written, relative to the API's content root. Default <c>App_Data/setup-code.txt</c>.</summary>
    public string CodeFile { get; set; } = "App_Data/setup-code.txt";
}

/// <summary>
/// Decides whether a setup request must carry the setup code. The person installing NestSlate at home should not
/// have to look for a code, so requests from this machine or the local network are let through without one, but only
/// for a while after start-up, and never when the request came through a proxy NestSlate does not trust.
/// </summary>
public static class SetupAccess
{
    /// <summary>Whether the setup code is required for this request.</summary>
    /// <param name="options">The setup settings.</param>
    /// <param name="startedAtUtc">When this process started (<see cref="SetupState.StartedAtUtc"/>).</param>
    /// <param name="nowUtc">The current time.</param>
    /// <param name="remote">The client address as ASP.NET Core sees it (after trusted forwarded headers are applied).</param>
    /// <param name="untrustedForwarding">
    /// The request still carries <c>X-Forwarded-For</c> or <c>Forwarded</c>: it came through a proxy that is not in
    /// <c>ReverseProxy:KnownProxies</c>, so the address is the proxy's, not the person's.
    /// </param>
    /// <returns><c>true</c> when the code must be given.</returns>
    public static bool CodeRequired(SetupOptions options, DateTime startedAtUtc, DateTime nowUtc, IPAddress? remote, bool untrustedForwarding)
    {
        if (options.RequireCode || untrustedForwarding) return true;
        if (nowUtc - startedAtUtc > TimeSpan.FromMinutes(options.OpenWindowMinutes)) return true;
        return remote is null || !IsLocalNetwork(remote);
    }

    /// <summary>
    /// Whether an address is this machine or a private network: loopback, 10/8, 172.16/12, 192.168/16, IPv6 unique-local
    /// (fc00::/7) and link-local (fe80::/10). Shared carrier-grade NAT (100.64/10) is not counted.
    /// </summary>
    /// <param name="address">The address to check.</param>
    /// <returns><c>true</c> for a local or private address.</returns>
    public static bool IsLocalNetwork(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6) address = address.MapToIPv4();
        if (IPAddress.IsLoopback(address)) return true;
        if (address.AddressFamily == AddressFamily.InterNetwork)
        {
            var b = address.GetAddressBytes();
            return b[0] == 10 || (b[0] == 172 && b[1] is >= 16 and <= 31) || (b[0] == 192 && b[1] == 168);
        }
        return address.AddressFamily == AddressFamily.InterNetworkV6 && (address.IsIPv6UniqueLocal || address.IsIPv6LinkLocal);
    }
}
