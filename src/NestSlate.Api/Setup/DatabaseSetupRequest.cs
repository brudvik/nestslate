using System.Text.RegularExpressions;
using NestSlate.Infrastructure.Persistence;

namespace NestSlate.Api.Setup;

/// <summary>
/// The database step of first-run setup.
/// </summary>
/// <param name="Code">The setup code, when <c>GET /api/setup</c> says it is required; otherwise empty.</param>
/// <param name="Host">MySQL server host name or IP address.</param>
/// <param name="Port">MySQL port.</param>
/// <param name="Database">Database name: letters, digits and underscore, at most 64.</param>
/// <param name="UserName">The application's MySQL account; stored.</param>
/// <param name="Password">Its password; stored encrypted.</param>
/// <param name="AdminUserName">Optional administrator account that creates the database and tables once; never stored.</param>
/// <param name="AdminPassword">The administrator's password; never stored.</param>
public sealed partial record DatabaseSetupRequest(string? Code, string Host, int Port, string Database, string UserName, string Password,
    string? AdminUserName, string? AdminPassword)
{
    [GeneratedRegex("^[A-Za-z0-9_]{1,64}$")]
    private static partial Regex DatabaseName();

    [GeneratedRegex(@"^[A-Za-z0-9.\-:\[\]]{1,253}$")]
    private static partial Regex HostName();

    /// <summary>Checks the fields.</summary>
    /// <returns>A translation key for the first problem, or <c>null</c> when the request is valid.</returns>
    public string? Validate()
    {
        if (string.IsNullOrWhiteSpace(Host) || !HostName().IsMatch(Host.Trim())) return "database.host_required";
        if (Port is < 1 or > 65535) return "database.port_invalid";
        if (string.IsNullOrWhiteSpace(Database) || !DatabaseName().IsMatch(Database.Trim())) return "database.name_invalid";
        if (string.IsNullOrWhiteSpace(UserName)) return "database.user_required";
        return null;
    }

    /// <summary>Whether an administrator account was given.</summary>
    public bool HasAdmin => !string.IsNullOrWhiteSpace(AdminUserName);

    /// <summary>The settings that are stored: the application account.</summary>
    /// <returns>The settings.</returns>
    public DatabaseSettings ToSettings() => new(Host.Trim(), Port, Database.Trim(), UserName.Trim(), Password ?? "");

    /// <summary>The account that creates tables: the administrator when given, else the application account.</summary>
    /// <returns>The settings to migrate with.</returns>
    public DatabaseSettings SchemaOwner() => HasAdmin ? ToSettings().WithAccount(AdminUserName!.Trim(), AdminPassword ?? "") : ToSettings();
}
