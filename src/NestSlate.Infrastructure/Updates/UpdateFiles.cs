using System.Text.Json;
using System.Text.Json.Serialization;

namespace NestSlate.Infrastructure.Updates;

/// <summary>Where an update stands, as the updater reports it.</summary>
public enum UpdatePhase
{
    /// <summary>Nothing running.</summary>
    Idle = 0,

    /// <summary>Asking GitHub for the latest release.</summary>
    Checking = 1,

    /// <summary>Downloading the package.</summary>
    Downloading = 2,

    /// <summary>Checking the package's signature.</summary>
    Verifying = 3,

    /// <summary>Copying the running version and the database aside.</summary>
    BackingUp = 4,

    /// <summary>NestSlate is stopped while its files are replaced.</summary>
    Installing = 5,

    /// <summary>Starting NestSlate again and waiting for it to answer.</summary>
    Starting = 6,

    /// <summary>The new version is running.</summary>
    Done = 7,

    /// <summary>The update failed before anything was changed.</summary>
    Failed = 8,

    /// <summary>The new version did not start; the previous one was put back.</summary>
    RolledBack = 9,
}

/// <summary>What the updater last wrote about itself and the releases it knows of.</summary>
/// <param name="Installed">The installed release.</param>
/// <param name="Latest">The newest release on GitHub, or <c>null</c> before the first check.</param>
/// <param name="NotesUrl">The release's page on GitHub.</param>
/// <param name="CheckedAtUtc">When GitHub was last asked.</param>
/// <param name="Phase">Where an update stands.</param>
/// <param name="Error">An error key (<c>update.*</c>) when the last step failed.</param>
/// <param name="HeartbeatUtc">When the updater last wrote; tells the portal whether it runs at all.</param>
/// <param name="Platform"><c>windows-iis</c> or <c>linux-systemd</c>.</param>
public sealed record UpdateStatus(string Installed, string? Latest, string? NotesUrl, DateTime? CheckedAtUtc, UpdatePhase Phase, string? Error,
    DateTime HeartbeatUtc, string Platform);

/// <summary>What a site administrator asked the updater to do.</summary>
/// <param name="Action"><c>check</c> or <c>install</c>.</param>
/// <param name="Version">For <c>install</c>: the release the administrator saw and chose.</param>
/// <param name="RequestedBy">The site administrator.</param>
/// <param name="RequestedAtUtc">When.</param>
public sealed record UpdateRequest(string Action, string? Version, Guid RequestedBy, DateTime RequestedAtUtc);

/// <summary>
/// The hand-over between NestSlate and its updater: two small JSON files in <c>{DataPath}/update</c>. The API only writes
/// a request and reads the status, so it needs no rights to replace files or stop services; the updater, which has
/// them, trusts nothing in the request but the action: it always installs the latest signed release from GitHub.
/// </summary>
/// <param name="dataPath">NestSlate's data folder, shared by the API, the workers and the updater.</param>
public sealed class UpdateFiles(string dataPath)
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    /// <summary>The folder the files live in.</summary>
    public string Folder { get; } = Path.Combine(dataPath, "update");

    private string StatusPath => Path.Combine(Folder, "status.json");

    private string RequestPath => Path.Combine(Folder, "request.json");

    /// <summary>Reads the updater's status.</summary>
    /// <returns>The status, or <c>null</c> when no updater has written one.</returns>
    public UpdateStatus? ReadStatus() => Read<UpdateStatus>(StatusPath);

    /// <summary>Writes the updater's status.</summary>
    /// <param name="status">The status.</param>
    public void WriteStatus(UpdateStatus status) => Write(StatusPath, status);

    /// <summary>Leaves a request for the updater; a newer request replaces an older one.</summary>
    /// <param name="request">The request.</param>
    public void WriteRequest(UpdateRequest request) => Write(RequestPath, request);

    /// <summary>Takes the waiting request, if any, so it runs once.</summary>
    /// <returns>The request, or <c>null</c>.</returns>
    public UpdateRequest? TakeRequest()
    {
        var request = Read<UpdateRequest>(RequestPath);
        if (File.Exists(RequestPath)) File.Delete(RequestPath);
        return request;
    }

    private static T? Read<T>(string path) where T : class
    {
        try
        {
            return File.Exists(path) ? JsonSerializer.Deserialize<T>(File.ReadAllText(path), Options) : null;
        }
        catch (Exception e) when (e is JsonException or IOException)
        {
            return null; // Half-written or locked: read again next time.
        }
    }

    private void Write<T>(string path, T value)
    {
        Directory.CreateDirectory(Folder);
        // Write aside, then move into place, so a reader never sees half a file.
        var temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(value, Options));
        File.Move(temp, path, overwrite: true);
    }
}
