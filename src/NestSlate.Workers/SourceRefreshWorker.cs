using NestSlate.Infrastructure.Persistence;

namespace NestSlate.Workers;

/// <summary>Fetches due sources (ISourceProvider) and stores snapshots. Displays never call sources themselves.</summary>
/// <param name="scopes">Creates a DI scope per run, so each run gets its own database context.</param>
/// <param name="connection">The database settings; empty until first-run setup has saved them.</param>
/// <param name="logger">Logs start-up and failures.</param>
public sealed class SourceRefreshWorker(IServiceScopeFactory scopes, DatabaseConnection connection, ILogger<SourceRefreshWorker> logger)
    : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Waits until a database is configured (first-run setup in the API writes it to the shared data folder) and
    /// answers as MySQL 8.4, then looks for due sources every 30 seconds until shutdown.
    /// </summary>
    /// <param name="stoppingToken">Signals shutdown.</param>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        while (!await TryConnectAsync(stoppingToken))
        {
            if (!await timer.WaitForNextTickAsync(stoppingToken)) return;
        }

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            // TODO: pick due SourceConnections, call the matching ISourceProvider, save SourceSnapshot, publish SourceDataUpdated.
        }
    }

    /// <summary>Checks the database once; a wrong MySQL version still stops the workers (the version guard).</summary>
    private async Task<bool> TryConnectAsync(CancellationToken ct)
    {
        if (!connection.IsConfigured)
        {
            logger.LogInformation("No database configured yet; waiting for first-run setup.");
            return false;
        }
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var version = await scope.ServiceProvider.GetRequiredService<NestSlateDbContext>().EnsureMySql84Async(ct);
            logger.LogInformation("Workers connected to MySQL {Version}", version);
            return true;
        }
        catch (MySql.Data.MySqlClient.MySqlException e) when (DatabaseProbe.ErrorCode(e) == "database.unreachable")
        {
            logger.LogWarning("The database does not answer; trying again in {Seconds} s.", Interval.TotalSeconds);
            return false;
        }
    }
}
