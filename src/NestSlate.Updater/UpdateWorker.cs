using NestSlate.Infrastructure.Updates;

namespace NestSlate.Updater;

/// <summary>
/// The updater's loop: says it is alive every half minute, looks for a new release now and then, and carries out what
/// a site administrator asked for in Admin. Installing always waits for that request; the updater never updates on its
/// own, so nobody is surprised by a restart in the middle of dinner.
/// </summary>
/// <param name="runner">Checks and installs.</param>
/// <param name="files">Requests from Admin.</param>
/// <param name="options">How often to check.</param>
/// <param name="log">Unexpected errors.</param>
public sealed class UpdateWorker(UpdateRunner runner, UpdateFiles files, UpdaterOptions options, ILogger<UpdateWorker> log) : BackgroundService
{
    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var nextCheck = DateTime.MinValue;
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var request = files.TakeRequest();
                if (request?.Action == "install") await runner.InstallAsync(request.Version, stoppingToken);
                else if (request?.Action == "check" || DateTime.UtcNow >= nextCheck)
                {
                    await runner.CheckAsync(stoppingToken);
                    nextCheck = DateTime.UtcNow + options.CheckInterval;
                }
                runner.Heartbeat();
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                log.LogError(e, "The updater's loop failed; trying again shortly.");
            }
            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
        }
    }
}
