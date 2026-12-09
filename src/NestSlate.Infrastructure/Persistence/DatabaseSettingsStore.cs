using System.Text.Json;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Platform;

namespace NestSlate.Infrastructure.Persistence;

/// <summary>
/// Keeps the database settings from first-run setup in <c>database.json</c> in NestSlate's data folder, with the
/// password encrypted by Data Protection (keys on disk, not in the database). The API and the workers read the same
/// file, so they must share <c>NestSlate:DataPath</c>.
/// </summary>
/// <param name="path">The full path of <c>database.json</c>.</param>
/// <param name="secrets">Encrypts and decrypts the password.</param>
public sealed class DatabaseSettingsStore(string path, ISecretProtector secrets)
{
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    /// <summary>The file's full path.</summary>
    public string FilePath => path;

    /// <summary>When the file was last written, or <c>null</c> when there is none; used to notice changes.</summary>
    public DateTime? LastWriteUtc => File.Exists(path) ? File.GetLastWriteTimeUtc(path) : null;

    /// <summary>Reads the settings.</summary>
    /// <returns>The settings, or <c>null</c> when none are saved.</returns>
    public DatabaseSettings? Load()
    {
        if (!File.Exists(path)) return null;
        var stored = JsonSerializer.Deserialize<Stored>(File.ReadAllText(path))
            ?? throw new InvalidOperationException($"{path} is empty or invalid.");
        var password = stored.PasswordProtected is { Length: > 0 } p ? secrets.Unprotect(SecretPurposes.DatabasePassword, p) : "";
        return new DatabaseSettings(stored.Host, stored.Port, stored.Database, stored.UserName, password);
    }

    /// <summary>Writes the settings, replacing the file in one step so a reader never sees half a file.</summary>
    /// <param name="settings">The settings to store.</param>
    public void Save(DatabaseSettings settings)
    {
        var stored = new Stored(settings.Host.Trim(), settings.Port, settings.Database.Trim(), settings.UserName.Trim(),
            settings.Password.Length > 0 ? secrets.Protect(SecretPurposes.DatabasePassword, settings.Password) : null);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(stored, Json));
        File.Move(temp, path, overwrite: true);
    }

    /// <summary>Removes the settings, so first-run setup asks for a database again.</summary>
    public void Delete()
    {
        if (File.Exists(path)) File.Delete(path);
    }

    /// <summary>The file's shape: everything readable except the password.</summary>
    private sealed record Stored(string Host, int Port, string Database, string UserName, string? PasswordProtected);
}
