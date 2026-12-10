using System.Diagnostics;
using NestSlate.Infrastructure.Persistence;

namespace NestSlate.Updater;

/// <summary>
/// Dumps NestSlate's database with <c>mysqldump</c> before an update, so the site administrator can go back if a later
/// database update goes wrong. The password goes in a short-lived options file readable by the updater only, never on
/// the command line where other users could see it.
/// </summary>
/// <param name="connection">NestSlate's database, as the API and the workers use it.</param>
/// <param name="options">Where <c>mysqldump</c> is.</param>
/// <param name="log">Notes when there is nothing to dump with.</param>
public sealed class DatabaseBackup(DatabaseConnection connection, UpdaterOptions options, ILogger<DatabaseBackup> log)
{
    /// <summary>Dumps the database into a folder.</summary>
    /// <param name="folder">The backup folder.</param>
    /// <param name="ct">Cancellation.</param>
    /// <returns>The dump's path, or <c>null</c> when there is no database or no <c>mysqldump</c>.</returns>
    /// <exception cref="InvalidOperationException">mysqldump failed.</exception>
    public async Task<string?> DumpAsync(string folder, CancellationToken ct)
    {
        if (connection.Current is not { } current) return null;
        var tool = options.MysqldumpPath ?? FindOnPath(OperatingSystem.IsWindows() ? "mysqldump.exe" : "mysqldump");
        if (tool is null)
        {
            log.LogWarning("mysqldump was not found; the update backs up files only.");
            return null;
        }
        var db = DatabaseSettings.FromConnectionString(current);
        var defaults = Path.Combine(folder, "mysql.cnf");
        var dump = Path.Combine(folder, "database.sql");
        await File.WriteAllTextAsync(defaults, $"[client]\nhost={db.Host}\nport={db.Port}\nuser={db.UserName}\npassword=\"{db.Password.Replace("\"", "\\\"")}\"\n", ct);
        if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(defaults, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        try
        {
            var start = new ProcessStartInfo(tool) { RedirectStandardError = true, UseShellExecute = false };
            foreach (var arg in new[] { $"--defaults-extra-file={defaults}", "--single-transaction", "--no-tablespaces", "--routines",
                $"--result-file={dump}", db.Database }) start.ArgumentList.Add(arg);
            using var process = Process.Start(start) ?? throw new InvalidOperationException("mysqldump did not start.");
            var errors = await process.StandardError.ReadToEndAsync(ct);
            await process.WaitForExitAsync(ct);
            if (process.ExitCode != 0) throw new InvalidOperationException($"mysqldump failed: {errors}");
            return dump;
        }
        finally
        {
            File.Delete(defaults);
        }
    }

    private static string? FindOnPath(string name) =>
        (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator)
            .Select(dir => Path.Combine(dir.Trim('"'), name)).FirstOrDefault(File.Exists);
}
