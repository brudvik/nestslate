using NestSlate.Infrastructure.Persistence;

namespace NestSlate.Workers;

/// <summary>Fetches due sources (ISourceProvider) and stores snapshots. Displays never call sources themselves.</summary>
/// <param name="scopes">Creates a DI scope per run, so each run gets its own database context.</param>
/// <param name="logger">Logs start-up and failures.</param>
public sealed class SourceRefreshWorker(IServiceScopeFactory scopes, ILogger<SourceRefreshWorker> logger) : BackgroundService
{
    /// <summary>Checks the database version once, then looks for due sources every 30 seconds until shutdown.</summary>
    /// <param name="stoppingToken">Signals shutdown.</param>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await using (var scope = scopes.CreateAsyncScope())
        {
            var version = await scope.ServiceProvider.GetRequiredService<NestSlateDbContext>().EnsureMySql84Async(stoppingToken);
            logger.LogInformation("Workers connected to MySQL {Version}", version);
        }

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(30));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            // TODO: pick due SourceConnections, call the matching ISourceProvider, save SourceSnapshot, publish SourceDataUpdated.
        }
    }
}
