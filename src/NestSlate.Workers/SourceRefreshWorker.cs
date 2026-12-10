using NestSlate.Application.Abstractions;
using NestSlate.Application.Platform;
using NestSlate.Application.Sources;
using NestSlate.Infrastructure.Persistence;

namespace NestSlate.Workers;

/// <summary>
/// Fetches what screens show (weather, calendars, waste collection) when it is due and stores snapshots. Displays never
/// call sources themselves, and data no screen shows is not fetched.
/// </summary>
/// <param name="scopes">Creates a DI scope per run, so each run gets its own database context.</param>
/// <param name="fetcher">Runs one job.</param>
/// <param name="connection">The database settings; empty until first-run setup has saved them.</param>
/// <param name="logger">Logs start-up and failures.</param>
public sealed class SourceRefreshWorker(IServiceScopeFactory scopes, SourceFetcher fetcher, DatabaseConnection connection,
    ILogger<SourceRefreshWorker> logger)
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

        do
        {
            try
            {
                await RunOnceAsync(stoppingToken);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                logger.LogError(e, "Refreshing sources failed; trying again in {Seconds} s.", Interval.TotalSeconds);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    /// <summary>Fetches up to 20 due jobs, one at a time (MET asks clients not to hammer it).</summary>
    /// <param name="ct">Signals shutdown.</param>
    /// <returns>A task.</returns>
    public async Task RunOnceAsync(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var dispatcher = scope.ServiceProvider.GetRequiredService<IDispatcher>();
        var jobs = await dispatcher.Query<ListDueSourceJobs, IReadOnlyList<SourceJob>>(new ListDueSourceJobs(20), ct);
        if (jobs.Count == 0) return;
        var settings = await dispatcher.Query<GetSourceSettings, SourceSettingsView>(new GetSourceSettings(), ct);
        var wasteKey = await dispatcher.Query<GetWasteKey, string?>(new GetWasteKey(), ct);
        foreach (var job in jobs)
        {
            var result = await fetcher.FetchAsync(job, settings, wasteKey, ct);
            await dispatcher.Send(result, ct);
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
