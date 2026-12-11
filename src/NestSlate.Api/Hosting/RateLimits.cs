using System.Threading.RateLimiting;

namespace NestSlate.Api.Hosting;

/// <summary>Rate-limit policies. Sign-in and setup endpoints are limited per client address to slow down guessing.</summary>
public static class RateLimits
{
    /// <summary>Policy for sign-in and setup: 10 requests per minute per client address.</summary>
    public const string Auth = "auth";

    /// <summary>
    /// Policy for displays asking for a pairing code: 12 per minute per address. A display needs one every five
    /// minutes; the limit only stops someone filling the table.
    /// </summary>
    public const string Pairing = "pairing";

    /// <summary>Policy for the place search: 60 per minute per address, enough for typing, too little to scrape.</summary>
    public const string Search = "search";

    /// <summary>Switching from a display and setting up smart-home connections: 30 a minute per address.</summary>
    public const string SmartHome = "smarthome";

    /// <summary>Webhooks posting messages: 30 a minute per address, enough for any home automation.</summary>
    public const string Hooks = "hooks";

    /// <summary>Registers the policies.</summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same service collection.</returns>
    public static IServiceCollection AddNestSlateRateLimits(this IServiceCollection services) =>
        services.AddRateLimiter(o =>
        {
            o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            o.AddPolicy(Auth, http => RateLimitPartition.GetFixedWindowLimiter(
                http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
            o.AddPolicy(Pairing, http => RateLimitPartition.GetFixedWindowLimiter(
                http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 12, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
            o.AddPolicy(Search, http => RateLimitPartition.GetFixedWindowLimiter(
                http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 60, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
            o.AddPolicy(SmartHome, http => RateLimitPartition.GetFixedWindowLimiter(
                http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
            o.AddPolicy(Hooks, http => RateLimitPartition.GetFixedWindowLimiter(
                http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
        });
}
