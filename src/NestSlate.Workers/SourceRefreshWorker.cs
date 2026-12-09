using NestSlate.Infrastructure.Persistence;

namespace NestSlate.Workers;

/// <summary>Fetches due sources (ISourceProvider) and stores snapshots. Displays never call sources themselves.</summary>
public sealed class SourceRefreshWorker(IServiceScopeFactory scopes, ILogger<SourceRefreshWorker> logger) : BackgroundService
{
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
