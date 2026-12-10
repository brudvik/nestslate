using NestSlate.Application.Abstractions;

namespace NestSlate.Infrastructure.Updates;

/// <summary><see cref="IUpdateChannel"/> through the files in <c>{DataPath}/update</c> (<see cref="UpdateFiles"/>).</summary>
/// <param name="files">The files.</param>
/// <param name="time">The current time.</param>
internal sealed class UpdateChannel(UpdateFiles files, TimeProvider time) : IUpdateChannel
{
    /// <summary>The updater writes at least this often; quieter than this, it is taken as not running.</summary>
    public static readonly TimeSpan HeartbeatWindow = TimeSpan.FromMinutes(5);

    /// <inheritdoc />
    public UpdateView Status(string running)
    {
        var s = files.ReadStatus();
        var alive = s is not null && time.GetUtcNow().UtcDateTime - s.HeartbeatUtc < HeartbeatWindow;
        return new UpdateView(running, s?.Latest, ReleaseVersion.IsNewer(s?.Latest, running), s?.NotesUrl, s?.CheckedAtUtc,
            (s?.Phase ?? UpdatePhase.Idle).ToString(), s?.Error, alive, s?.Platform);
    }

    /// <inheritdoc />
    public void RequestCheck(Guid actorId) => files.WriteRequest(new UpdateRequest("check", null, actorId, time.GetUtcNow().UtcDateTime));

    /// <inheritdoc />
    public void RequestInstall(string version, Guid actorId) =>
        files.WriteRequest(new UpdateRequest("install", version, actorId, time.GetUtcNow().UtcDateTime));
}
