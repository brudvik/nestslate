using System.Net;
using System.Net.Sockets;

namespace NestSlate.Sources;

/// <summary>
/// HTTP for links typed by families. A family administrator can enter any address, so the server checks where each
/// connection actually goes (after DNS, and again for every redirect): never this machine, link-local addresses
/// (including cloud metadata at 169.254.169.254), multicast or unspecified addresses. Addresses on the local network
/// are allowed, because self-hosted calendars often live there. Answers are capped in size and time.
/// </summary>
public static class SafeHttp
{
    /// <summary>Largest answer read, in bytes.</summary>
    public const int MaxBytes = 2 * 1024 * 1024;

    /// <summary>Creates the handler for an <see cref="HttpClient"/> that fetches family links.</summary>
    /// <returns>The handler.</returns>
    public static SocketsHttpHandler CreateHandler() => new()
    {
        AllowAutoRedirect = true,
        MaxAutomaticRedirections = 3,
        AutomaticDecompression = DecompressionMethods.All,
        ConnectTimeout = TimeSpan.FromSeconds(10),
        PooledConnectionLifetime = TimeSpan.FromMinutes(5), // re-resolve, and re-check, host names regularly
        ConnectCallback = ConnectAsync,
    };

    /// <summary>Whether an address may be connected to.</summary>
    /// <param name="address">The resolved address.</param>
    /// <returns><c>true</c> when allowed.</returns>
    public static bool IsAllowed(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6) address = address.MapToIPv4();
        if (IPAddress.IsLoopback(address) || address.Equals(IPAddress.Any) || address.Equals(IPAddress.IPv6Any)) return false;
        if (address.AddressFamily == AddressFamily.InterNetworkV6)
        {
            return !(address.IsIPv6LinkLocal || address.IsIPv6Multicast || address.IsIPv6SiteLocal);
        }
        var b = address.GetAddressBytes();
        return !(b[0] == 0 || b[0] == 127 || (b[0] == 169 && b[1] == 254) || b[0] >= 224);
    }

    /// <summary>
    /// Downloads a text document (calendar, feed) through a client made with <see cref="CreateHandler"/>, capped at
    /// <see cref="MaxBytes"/>, turning every failure into a <see cref="SourceException"/>.
    /// </summary>
    /// <param name="http">The client.</param>
    /// <param name="url">The address.</param>
    /// <param name="ct">Cancellation.</param>
    /// <returns>The text.</returns>
    public static async Task<string> DownloadAsync(HttpClient http, string url, CancellationToken ct)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.UserAgent.ParseAdd("NestSlate/1.0");
            using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
            if (!response.IsSuccessStatusCode) throw new SourceException(ErrorFor(response.StatusCode));
            return await ReadLimitedAsync(response, ct);
        }
        catch (HttpRequestException e) when (e.InnerException is SourceException inner)
        {
            throw inner;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            throw new SourceException(SourceErrors.Unreachable);
        }
    }

    /// <summary>Reads a body, refusing anything over <see cref="MaxBytes"/>.</summary>
    /// <param name="response">The response.</param>
    /// <param name="ct">Cancels the read.</param>
    /// <returns>The body as text.</returns>
    /// <exception cref="SourceException"><see cref="SourceErrors.TooLarge"/>.</exception>
    public static async Task<string> ReadLimitedAsync(HttpResponseMessage response, CancellationToken ct)
    {
        if (response.Content.Headers.ContentLength > MaxBytes) throw new SourceException(SourceErrors.TooLarge);
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = await stream.ReadAsync(chunk, ct)) > 0)
        {
            if (buffer.Length + read > MaxBytes) throw new SourceException(SourceErrors.TooLarge);
            buffer.Write(chunk, 0, read);
        }
        return System.Text.Encoding.UTF8.GetString(buffer.GetBuffer(), 0, (int)buffer.Length);
    }

    /// <summary>Maps an HTTP status to an error code.</summary>
    /// <param name="status">The status.</param>
    /// <returns>The code.</returns>
    public static string ErrorFor(HttpStatusCode status) => status switch
    {
        HttpStatusCode.NotFound or HttpStatusCode.Gone => SourceErrors.NotFound,
        HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => SourceErrors.Denied,
        _ => SourceErrors.Unreachable,
    };

    private static async ValueTask<Stream> ConnectAsync(SocketsHttpConnectionContext context, CancellationToken ct)
    {
        var addresses = await Dns.GetHostAddressesAsync(context.DnsEndPoint.Host, ct);
        var allowed = addresses.Where(IsAllowed).ToArray();
        if (allowed.Length == 0) throw new SourceException(SourceErrors.ForbiddenAddress);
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
