using Microsoft.Extensions.Logging;

namespace NestSlate.Infrastructure.Persistence;

/// <summary>Where the connection string comes from.</summary>
public enum DatabaseSource
{
    /// <summary>Nothing configured yet: first-run setup asks for a database.</summary>
    None,

    /// <summary><c>ConnectionStrings:NestSlate</c> in appsettings or environment variables; setup cannot change it.</summary>
    Configuration,

    /// <summary><c>database.json</c>, written by first-run setup.</summary>
    SetupFile,
}

/// <summary>
/// The current connection string. Configuration wins when set; otherwise the file from first-run setup is used, and
/// re-read when it changes, so the workers pick up a database saved by the API without a restart.
/// </summary>
public sealed class DatabaseConnection
{
    private readonly string? _configured;
    private readonly DatabaseSettingsStore _store;
    private readonly ILogger<DatabaseConnection> _log;
    private readonly Lock _gate = new();
    private DateTime? _loadedWriteUtc;
    private string? _fromFile;

    /// <summary>Creates the connection holder.</summary>
    /// <param name="configured">The configured connection string, or <c>null</c>/empty when not set.</param>
    /// <param name="store">The setup file.</param>
    /// <param name="log">Logs when the file cannot be read (never its content).</param>
    public DatabaseConnection(string? configured, DatabaseSettingsStore store, ILogger<DatabaseConnection> log)
    {
        _configured = string.IsNullOrWhiteSpace(configured) ? null : configured;
        _store = store;
        _log = log;
    }

    /// <summary>Where the connection string comes from now.</summary>
    public DatabaseSource Source => _configured is not null ? DatabaseSource.Configuration
        : HasSettings ? DatabaseSource.SetupFile : DatabaseSource.None;

    /// <summary>Whether a usable connection string exists now.</summary>
    public bool IsConfigured => Current is not null;

    /// <summary>
    /// Whether settings exist at all, even if they cannot be read right now. First-run setup offers the database step
    /// only when this is <c>false</c>, so a broken or unreachable database never reopens it.
    /// </summary>
    public bool HasSettings => _configured is not null || _store.LastWriteUtc is not null;

    /// <summary>The connection string, or <c>null</c> when nothing is configured.</summary>
    public string? Current
    {
        get
        {
            if (_configured is not null) return _configured;
            lock (_gate)
            {
                var written = _store.LastWriteUtc;
                if (written != _loadedWriteUtc) Reload(written);
                return _fromFile;
            }
        }
    }

    /// <summary>Stores new settings from first-run setup and uses them at once.</summary>
    /// <param name="settings">The tested settings.</param>
    /// <exception cref="InvalidOperationException">The connection string comes from configuration.</exception>
    public void Save(DatabaseSettings settings)
    {
        if (_configured is not null) throw new InvalidOperationException("The database is set in configuration and cannot be changed here.");
        lock (_gate)
        {
            _store.Save(settings);
            Reload(_store.LastWriteUtc);
        }
    }

    private void Reload(DateTime? written)
    {
        _loadedWriteUtc = written;
        try
        {
            _fromFile = _store.Load()?.ToConnectionString();
        }
        catch (Exception e) when (e is IOException or System.Text.Json.JsonException or System.Security.Cryptography.CryptographicException or InvalidOperationException)
        {
            _log.LogError(e, "Could not read the database settings in {Path}.", _store.FilePath);
            _fromFile = null;
        }
    }
}
