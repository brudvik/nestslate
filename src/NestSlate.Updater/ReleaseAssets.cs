using System.Text.RegularExpressions;

namespace NestSlate.Updater;

/// <summary>
/// The names of the files in a GitHub release, made by <c>build/package.ps1</c>: <c>NestSlate.{version}.{date}.zip</c>,
/// its signature <c>NestSlate.{version}.{date}.zip.sig</c> and the updater <c>NestSlate.Updater.{version}.{date}.zip</c>.
/// The date is the day the package was built (<c>yyyy-MM-dd</c>), so a person can tell the files apart in a download
/// folder; it is not known in advance, so the updater matches it as a pattern. The version in the name must be the
/// release's own: a package of another version attached by mistake is never installed.
/// </summary>
public static class ReleaseAssets
{
    /// <summary>Whether <paramref name="name"/> is the NestSlate package of <paramref name="version"/>.</summary>
    /// <param name="name">An asset's file name.</param>
    /// <param name="version">The release's version, for example <c>1.4.0</c>.</param>
    /// <returns><c>true</c> for <c>NestSlate.1.4.0.2026-12-11.zip</c>, <c>false</c> for its signature, the updater or
    /// another version.</returns>
    public static bool IsPackage(string name, string version) =>
        Regex.IsMatch(name, $@"^NestSlate\.{Regex.Escape(version)}\.\d{{4}}-\d{{2}}-\d{{2}}\.zip$", RegexOptions.None,
            TimeSpan.FromSeconds(1));

    /// <summary>The signature's name for a package.</summary>
    /// <param name="package">The package's file name.</param>
    /// <returns>The package's name with <c>.sig</c> added.</returns>
    public static string SignatureOf(string package) => package + ".sig";
}
