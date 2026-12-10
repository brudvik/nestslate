using System.Diagnostics;
using System.Runtime.Versioning;
using System.ServiceProcess;

namespace NestSlate.Updater;

/// <summary>Stops and starts NestSlate on the platform it runs on, while its files are replaced.</summary>
public interface IAppControl
{
    /// <summary><c>windows-iis</c> or <c>linux-systemd</c>, shown in Admin.</summary>
    string Platform { get; }

    /// <summary>Stops the API and the workers.</summary>
    /// <param name="ct">Cancellation.</param>
    Task StopAsync(CancellationToken ct);

    /// <summary>Starts them again.</summary>
    /// <param name="ct">Cancellation.</param>
    Task StartAsync(CancellationToken ct);
}

/// <summary>
/// Windows with IIS: <c>app_offline.htm</c> in the API's folder makes IIS stop the site and answer «updating» until the
/// file is removed; the workers are a Windows service.
/// </summary>
/// <param name="options">Paths and the workers' service name.</param>
[SupportedOSPlatform("windows")]
public sealed class WindowsIisControl(UpdaterOptions options) : IAppControl
{
    private string Offline => Path.Combine(options.AppPath, "api", "app_offline.htm");

    /// <inheritdoc />
    public string Platform => "windows-iis";

    /// <inheritdoc />
    public async Task StopAsync(CancellationToken ct)
    {
        await File.WriteAllTextAsync(Offline,
            "<!doctype html><meta charset=utf-8><title>NestSlate</title><p>NestSlate oppdateres / is updating …</p>", ct);
        await SetServiceAsync(running: false, ct);
    }

    /// <inheritdoc />
    public async Task StartAsync(CancellationToken ct)
    {
        await SetServiceAsync(running: true, ct);
        if (File.Exists(Offline)) File.Delete(Offline);
    }

    private Task SetServiceAsync(bool running, CancellationToken ct) => Task.Run(() =>
    {
        using var service = new ServiceController(options.WorkersService);
        var target = running ? ServiceControllerStatus.Running : ServiceControllerStatus.Stopped;
        if (service.Status == target) return;
        if (running) service.Start();
        else service.Stop();
        service.WaitForStatus(target, TimeSpan.FromMinutes(1));
    }, ct);
}

/// <summary>Linux: the API (behind nginx or Caddy) and the workers are systemd units.</summary>
/// <param name="options">The units' names.</param>
public sealed class LinuxSystemdControl(UpdaterOptions options) : IAppControl
{
    /// <inheritdoc />
    public string Platform => "linux-systemd";

    /// <inheritdoc />
    public Task StopAsync(CancellationToken ct) => SystemctlAsync("stop", ct);

    /// <inheritdoc />
    public Task StartAsync(CancellationToken ct) => SystemctlAsync("start", ct);

    private async Task SystemctlAsync(string verb, CancellationToken ct)
    {
        var start = new ProcessStartInfo("systemctl") { RedirectStandardError = true, UseShellExecute = false };
        foreach (var arg in new[] { verb, options.ApiService, options.WorkersService }) start.ArgumentList.Add(arg);
        using var process = Process.Start(start) ?? throw new InvalidOperationException("systemctl did not start.");
        await process.WaitForExitAsync(ct);
        if (process.ExitCode != 0) throw new InvalidOperationException($"systemctl {verb} failed: {await process.StandardError.ReadToEndAsync(ct)}");
    }
}
