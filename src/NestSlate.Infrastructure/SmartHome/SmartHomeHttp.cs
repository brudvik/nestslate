using System.Net;
using System.Net.Sockets;
using NestSlate.Application.Abstractions;

namespace NestSlate.Infrastructure.SmartHome;

/// <summary>
/// The HTTP client for smart-home systems. They live on the home network, often on the same machine, so private and
/// loopback addresses are allowed (unlike calendar links); link-local addresses (cloud metadata at 169.254.169.254),
/// multicast and "any" are refused. No redirects are followed, answers are capped, and a slow system gives up fast.
/// </summary>
internal static class SmartHomeHttp
{
    /// <summary>The largest answer read; a big Home Assistant install sends a few hundred kB of states.</summary>
    public const int MaxBytes = 4 * 1024 * 1024;

    /// <summary>A client for the gateway.</summary>
    /// <returns>The client.</returns>
    public static HttpClient Create() => new(new SocketsHttpHandler
    {
        AllowAutoRedirect = false,
        AutomaticDecompression = DecompressionMethods.All,
        ConnectTimeout = TimeSpan.FromSeconds(4),
        PooledConnectionLifetime = TimeSpan.FromMinutes(5),
        ConnectCallback = ConnectAsync,
    })
    { Timeout = TimeSpan.FromSeconds(8), MaxResponseContentBufferSize = MaxBytes };

    /// <summary>Whether an address may be connected to.</summary>
    /// <param name="address">The address.</param>
    /// <returns>Whether it may.</returns>
    public static bool IsAllowed(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6) address = address.MapToIPv4();
        if (address.Equals(IPAddress.Any) || address.Equals(IPAddress.IPv6Any)) return false;
        if (address.AddressFamily == AddressFamily.InterNetworkV6) return !(address.IsIPv6LinkLocal || address.IsIPv6Multicast);
        var b = address.GetAddressBytes();
        return !(b[0] == 0 || (b[0] == 169 && b[1] == 254) || b[0] >= 224);
    }

    private static async ValueTask<Stream> ConnectAsync(SocketsHttpConnectionContext context, CancellationToken ct)
    {
        IPAddress[] addresses;
        try
        {
            addresses = await Dns.GetHostAddressesAsync(context.DnsEndPoint.Host, ct);
        }
        catch (SocketException)
        {
            throw new SmartHomeException("smarthome.unreachable");
        }
        var allowed = addresses.Where(IsAllowed).ToArray();
        if (allowed.Length == 0) throw new SmartHomeException("smarthome.unreachable");
        var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
        try
        {
            await socket.ConnectAsync(allowed, context.DnsEndPoint.Port, ct);
            return new NetworkStream(socket, ownsSocket: true);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }
}
