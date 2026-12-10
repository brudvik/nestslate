using System.IO.Compression;
using NestSlate.Infrastructure.Updates;

namespace NestSlate.Updater;

/// <summary>
/// Checks for and installs NestSlate releases, one step at a time, telling Admin where it is through
/// <see cref="UpdateFiles"/>. Nothing on the server is touched until the package's signature holds; once NestSlate has
/// been stopped, any failure puts the previous version back. The database is dumped but never changed: database updates
/// still run from Admin afterwards, with an account allowed to change tables.
/// </summary>
/// <param name="releases">GitHub.</param>
/// <param name="signature">The release key.</param>
/// <param name="control">Stops and starts NestSlate.</param>
/// <param name="database">Dumps the database.</param>
/// <param name="files">The hand-over to Admin.</param>
/// <param name="health">Asks NestSlate whether it answers.</param>
/// <param name="options">Paths and timings.</param>
/// <param name="log">The update's course, for the server's log.</param>
public sealed class UpdateRunner(GitHubReleases releases, PackageSignature signature, IAppControl control, DatabaseBackup database,
    UpdateFiles files, HttpClient health, UpdaterOptions options, ILogger<UpdateRunner> log)
{
    private UpdateStatus _status = new("0.0.0", null, null, null, UpdatePhase.Idle, null, DateTime.UtcNow, control.Platform);

    /// <summary>Writes that the updater is alive, keeping what it last knew.</summary>
    public void Heartbeat() => Report(_status.Phase, _status.Error);

    /// <summary>Asks GitHub for the latest release.</summary>
    /// <param name="ct">Cancellation.</param>
    /// <returns>The release, or <c>null</c>.</returns>
    public async Task<Release?> CheckAsync(CancellationToken ct)
    {
        try
        {
            var latest = await releases.LatestAsync(ct);
            _status = _status with { Latest = latest?.Version, NotesUrl = latest?.NotesUrl, CheckedAtUtc = DateTime.UtcNow };
            Report(_status.Phase is UpdatePhase.Checking ? UpdatePhase.Idle : _status.Phase, _status.Error);
            return latest;
        }
        catch (HttpRequestException e)
        {
            log.LogWarning(e, "Could not ask GitHub for the latest NestSlate release.");
            return null;
        }
    }

    /// <summary>Installs a release, if it is still the latest and newer than the installed one.</summary>
    /// <param name="version">The release the site administrator chose.</param>
    /// <param name="ct">Cancellation.</param>
    public async Task InstallAsync(string? version, CancellationToken ct)
    {
        var release = await CheckAsync(ct);
        if (release is null || release.Version != version || !ReleaseVersion.IsNewer(release.Version, Installed)) return;
        if (!signature.HasKey) { Report(UpdatePhase.Failed, "update.no_release_key"); return; }

        var stamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");
        var staging = Path.Combine(options.StagingPath, release.Version);
        var backup = Path.Combine(options.BackupPath, $"{stamp}-{Installed}");
        try
        {
            if (Directory.Exists(staging)) Directory.Delete(staging, recursive: true);
            Directory.CreateDirectory(staging);
            Report(UpdatePhase.Downloading, null);
            var zip = Path.Combine(staging, "package.zip");
            await releases.DownloadAsync(release.PackageUrl, zip, ct);
            await releases.DownloadAsync(release.SignatureUrl, zip + ".sig", ct);
            Report(UpdatePhase.Verifying, null);
            if (!signature.IsValid(zip, await File.ReadAllBytesAsync(zip + ".sig", ct))) { Report(UpdatePhase.Failed, "update.bad_signature"); return; }
            ZipFile.ExtractToDirectory(zip, Path.Combine(staging, "package"));
            Report(UpdatePhase.BackingUp, null);
            Directory.CreateDirectory(backup);
            await database.DumpAsync(backup, ct);
            AppFiles.Copy(options.AppPath, Path.Combine(backup, "app"));
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            log.LogError(e, "Preparing NestSlate {Version} failed; nothing was changed.", release.Version);
            Report(UpdatePhase.Failed, "update.prepare_failed");
            return;
        }

        log.LogWarning("Installing NestSlate {Version} over {Installed}; backup in {Backup}.", release.Version, Installed, backup);
        if (await SwapAsync(Path.Combine(staging, "package"), ct))
        {
            Report(UpdatePhase.Done, null);
            Prune();
            return;
        }
        log.LogError("NestSlate {Version} did not start; putting the previous version back.", release.Version);
        await SwapAsync(Path.Combine(backup, "app"), ct);
        Report(UpdatePhase.RolledBack, "update.did_not_start");
    }

    private string Installed => AppFiles.InstalledVersion(options.AppPath);

    private async Task<bool> SwapAsync(string source, CancellationToken ct)
    {
        try
        {
            Report(UpdatePhase.Installing, null);
            await control.StopAsync(ct);
            await AppFiles.MirrorAsync(Path.Combine(source, "api"), Path.Combine(options.AppPath, "api"), ct);
            await AppFiles.MirrorAsync(Path.Combine(source, "workers"), Path.Combine(options.AppPath, "workers"), ct);
            File.Copy(Path.Combine(source, "VERSION"), Path.Combine(options.AppPath, "VERSION"), overwrite: true);
            Report(UpdatePhase.Starting, null);
            await control.StartAsync(ct);
            return await AnswersAsync(ct);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            log.LogError(e, "Replacing NestSlate's files failed.");
            return false;
        }
    }

    private async Task<bool> AnswersAsync(CancellationToken ct)
    {
        var until = DateTime.UtcNow + options.StartTimeout;
        while (DateTime.UtcNow < until)
        {
            try
            {
                using var response = await health.GetAsync(options.HealthUrl, ct);
                if (response.IsSuccessStatusCode) return true;
            }
            catch (HttpRequestException)
            {
                // Not up yet.
            }
            await Task.Delay(TimeSpan.FromSeconds(3), ct);
        }
        return false;
    }

    private void Prune()
    {
        if (!Directory.Exists(options.BackupPath)) return;
        foreach (var old in Directory.GetDirectories(options.BackupPath).Order().Reverse().Skip(options.KeepBackups))
        {
            Directory.Delete(old, recursive: true);
        }
        if (Directory.Exists(options.StagingPath)) Directory.Delete(options.StagingPath, recursive: true);
    }

    private void Report(UpdatePhase phase, string? error)
    {
        _status = _status with { Installed = Installed, Phase = phase, Error = error, HeartbeatUtc = DateTime.UtcNow, Platform = control.Platform };
        files.WriteStatus(_status);
    }
}
