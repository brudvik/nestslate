using Microsoft.EntityFrameworkCore;

namespace NestSlate.Infrastructure.Persistence;

/// <summary>
/// The server runs MySQL 5.7 (3306) and 8.4 (3308) side by side. A wrong port in a connection string must never send
/// migrations or data to 5.7, so the API and workers refuse to start unless the server says 8.4.
/// </summary>
public static class MySqlVersionGuard
{
    public const string RequiredPrefix = "8.4.";

    public static async Task<string> EnsureMySql84Async(this NestSlateDbContext db, CancellationToken ct = default)
    {
        var version = await db.Database.SqlQueryRaw<string>("SELECT VERSION() AS `Value`").SingleAsync(ct);
        if (!version.StartsWith(RequiredPrefix, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"NestSlate requires MySQL {RequiredPrefix}x, but the connection string points at MySQL {version}. " +
                "On the server MySQL 8.4 listens on port 3308, locally in Docker on 3311.");
        }
        return version;
    }
}
