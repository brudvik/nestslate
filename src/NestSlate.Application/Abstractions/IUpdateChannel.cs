namespace NestSlate.Application.Abstractions;

/// <summary>Where NestSlate's updates stand, for Admin.</summary>
/// <param name="Running">The release this server runs.</param>
/// <param name="Latest">The newest release the updater found, or <c>null</c> before it has checked.</param>
/// <param name="Available">Whether the latest release is newer than the running one.</param>
/// <param name="NotesUrl">The release's page on GitHub.</param>
/// <param name="CheckedAtUtc">When the updater last asked GitHub.</param>
/// <param name="Phase">Where an update stands: <c>Idle</c>, <c>Downloading</c> … <c>Done</c>, <c>Failed</c> or <c>RolledBack</c>.</param>
/// <param name="Error">An error key (<c>update.*</c>) when the last update failed.</param>
/// <param name="UpdaterRunning">Whether the updater has reported in lately; without it, updates are manual.</param>
/// <param name="Platform"><c>windows-iis</c> or <c>linux-systemd</c>, as the updater reports.</param>
public sealed record UpdateView(string Running, string? Latest, bool Available, string? NotesUrl, DateTime? CheckedAtUtc, string Phase,
    string? Error, bool UpdaterRunning, string? Platform);

/// <summary>
/// The hand-over to NestSlate's updater, a separate service with the rights to replace NestSlate's files. NestSlate
/// itself only reads the updater's status and leaves requests.
/// </summary>
public interface IUpdateChannel
{
    /// <summary>Reads where updates stand.</summary>
    /// <param name="running">The release this server runs.</param>
    /// <returns>The view.</returns>
    UpdateView Status(string running);

    /// <summary>Asks the updater to check GitHub now.</summary>
    /// <param name="actorId">The site administrator.</param>
    void RequestCheck(Guid actorId);

    /// <summary>Asks the updater to install the latest release.</summary>
    /// <param name="version">The release the administrator chose; the updater installs only that one, and only signed.</param>
    /// <param name="actorId">The site administrator.</param>
    void RequestInstall(string version, Guid actorId);
}
