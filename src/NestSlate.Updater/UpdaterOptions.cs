namespace NestSlate.Updater;

/// <summary>
/// Where NestSlate is installed and how to reach it, from the <c>Updater</c> section. The defaults fit the layout the
/// install scripts make: <c>{root}/app/api</c>, <c>{root}/app/workers</c>, <c>{root}/data</c>, <c>{root}/backups</c> and the
/// updater in <c>{root}/updater</c>.
/// </summary>
public sealed class UpdaterOptions
{
    /// <summary>The install root; default the folder above the updater's own.</summary>
    public string Root { get; set; } = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, ".."));

    /// <summary>The GitHub repository releases come from.</summary>
    public string Repository { get; set; } = "brudvik/nestslate";

    /// <summary>How often to look for a new release.</summary>
    public TimeSpan CheckInterval { get; set; } = TimeSpan.FromHours(6);

    /// <summary>NestSlate's health address, asked after an update; on IIS the first request also starts the site.</summary>
    public string HealthUrl { get; set; } = "http://localhost/health";

    /// <summary>How long NestSlate may take to answer after an update before it is rolled back.</summary>
    public TimeSpan StartTimeout { get; set; } = TimeSpan.FromMinutes(2);

    /// <summary><c>mysqldump</c> for the database backup; found on the PATH when not set. Without it, only files are backed up.</summary>
    public string? MysqldumpPath { get; set; }

    /// <summary>The workers' service name (Windows service or systemd unit).</summary>
    public string WorkersService { get; set; } = "nestslate-workers";

    /// <summary>The API's systemd unit on Linux (on Windows, IIS runs the API).</summary>
    public string ApiService { get; set; } = "nestslate-api";

    /// <summary>How many backups to keep.</summary>
    public int KeepBackups { get; set; } = 3;

    /// <summary>The running NestSlate: <c>{Root}/app</c>.</summary>
    public string AppPath => Path.Combine(Root, "app");

    /// <summary>NestSlate's data folder (database settings, keys, update status): <c>{Root}/data</c>.</summary>
    public string DataPath => Path.Combine(Root, "data");

    /// <summary>Backups: <c>{Root}/backups</c>.</summary>
    public string BackupPath => Path.Combine(Root, "backups");

    /// <summary>Downloads and unpacked packages: <c>{Root}/staging</c>.</summary>
    public string StagingPath => Path.Combine(Root, "staging");
}
