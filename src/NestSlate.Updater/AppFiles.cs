namespace NestSlate.Updater;

/// <summary>
/// Copies NestSlate's files: aside before an update, from a package during it, and back when it fails. Settings made on
/// the server are kept: <c>appsettings.Production.json</c>, <c>web.config</c> (IIS) and data folders inside the app.
/// </summary>
public static class AppFiles
{
    /// <summary>Names never replaced or removed in the target, because the server's owner made them.</summary>
    public static readonly IReadOnlySet<string> Kept = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "appsettings.Production.json", "web.config", "app_offline.htm", "App_Data", "logs",
    };

    /// <summary>
    /// Makes <paramref name="target"/> hold exactly what <paramref name="source"/> holds, except the kept names at its
    /// top level. Locked files (IIS letting go of the site) are retried for a while.
    /// </summary>
    /// <param name="source">The new files.</param>
    /// <param name="target">The folder to update.</param>
    /// <param name="ct">Cancellation.</param>
    public static async Task MirrorAsync(string source, string target, CancellationToken ct)
    {
        Directory.CreateDirectory(target);
        foreach (var old in Directory.EnumerateFileSystemEntries(target))
        {
            var name = Path.GetFileName(old);
            if (Kept.Contains(name) || Path.Exists(Path.Combine(source, name))) continue;
            await RetryAsync(() =>
            {
                if (Directory.Exists(old)) Directory.Delete(old, recursive: true);
                else File.Delete(old);
            }, ct);
        }
        foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(source, file);
            var top = relative.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)[0];
            var to = Path.Combine(target, relative);
            if (Kept.Contains(top) && Path.Exists(Path.Combine(target, top))) continue;
            Directory.CreateDirectory(Path.GetDirectoryName(to)!);
            await RetryAsync(() => File.Copy(file, to, overwrite: true), ct);
        }
    }

    /// <summary>Copies a whole folder, for a backup.</summary>
    /// <param name="source">The folder.</param>
    /// <param name="target">Where the copy goes; it must not exist.</param>
    public static void Copy(string source, string target)
    {
        foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            var to = Path.Combine(target, Path.GetRelativePath(source, file));
            Directory.CreateDirectory(Path.GetDirectoryName(to)!);
            File.Copy(file, to);
        }
    }

    /// <summary>The installed release, from <c>{app}/VERSION</c>.</summary>
    /// <param name="appPath">The app folder.</param>
    /// <returns>The release, or <c>0.0.0</c> when unknown.</returns>
    public static string InstalledVersion(string appPath)
    {
        var file = Path.Combine(appPath, "VERSION");
        return File.Exists(file) ? File.ReadAllText(file).Trim() : "0.0.0";
    }

    private static async Task RetryAsync(Action action, CancellationToken ct)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                action();
                return;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException && attempt < 30)
            {
                await Task.Delay(TimeSpan.FromSeconds(1), ct);
            }
        }
    }
}
