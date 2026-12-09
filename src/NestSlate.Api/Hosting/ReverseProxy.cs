using System.Net;
using Microsoft.AspNetCore.HttpOverrides;

namespace NestSlate.Api.Hosting;

/// <summary>
/// Forwarded headers from a reverse proxy (nginx, Caddy, a tunnel). Only proxies listed in
/// <c>ReverseProxy:KnownProxies</c> are trusted. A request that still carries a forwarding header afterwards came
/// through a proxy NestSlate does not trust, and first-run setup then asks for the setup code.
/// </summary>
public static class ReverseProxy
{
    /// <summary>Trusts the configured proxies only (not even loopback by default).</summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">Reads <c>ReverseProxy:KnownProxies</c> (IP addresses).</param>
    /// <returns>The same collection.</returns>
    public static IServiceCollection AddNestSlateReverseProxy(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
            foreach (var proxy in configuration.GetSection("ReverseProxy:KnownProxies").Get<string[]>() ?? [])
            {
                options.KnownProxies.Add(IPAddress.Parse(proxy));
            }
        });
        return services;
    }

    /// <summary>Whether the request still carries forwarding headers that no trusted proxy consumed.</summary>
    /// <param name="request">The request.</param>
    /// <returns><c>true</c> when the client address cannot be trusted.</returns>
    public static bool HasUntrustedForwarding(HttpRequest request) =>
        request.Headers.ContainsKey("X-Forwarded-For") || request.Headers.ContainsKey("Forwarded");
}
