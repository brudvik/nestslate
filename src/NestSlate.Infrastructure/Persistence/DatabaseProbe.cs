using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;

namespace NestSlate.Infrastructure.Persistence;

/// <summary>The outcome of trying a database: the server version, or a translation key saying what is wrong.</summary>
/// <param name="Version">The server version when the connection worked.</param>
/// <param name="ErrorCode">A key under <c>database.*</c> when it did not, for example <c>database.access_denied</c>.</param>
public sealed record DatabaseProbeResult(string? Version, string? ErrorCode)
{
    /// <summary>Whether the database can be used.</summary>
    public bool Ok => ErrorCode is null;
}

/// <summary>
/// Checks database settings from first-run setup and prepares the database: MySQL 8.4 only (the version guard), the
/// database created when an administrator account is given, and every migration applied.
/// </summary>
public static class DatabaseProbe
{
    /// <summary>Connects and checks that the server is MySQL 8.4.</summary>
    /// <param name="settings">The settings to try.</param>
    /// <param name="ct">Cancels the attempt.</param>
    /// <returns>The version, or what is wrong.</returns>
    public static async Task<DatabaseProbeResult> TestAsync(DatabaseSettings settings, CancellationToken ct = default)
    {
        try
        {
            await using var connection = new MySqlConnection(settings.ToConnectionString());
            await connection.OpenAsync(ct);
            await using var command = new MySqlCommand("SELECT VERSION()", connection);
            var version = (string)(await command.ExecuteScalarAsync(ct))!;
            return version.StartsWith(MySqlVersionGuard.RequiredPrefix, StringComparison.Ordinal)
                ? new DatabaseProbeResult(version, null)
                : new DatabaseProbeResult(version, "database.wrong_version");
        }
        catch (MySqlException e)
        {
            return new DatabaseProbeResult(null, ErrorCode(e));
        }
    }

    /// <summary>
    /// Creates the database when it is missing (only with an administrator account) and applies every migration with
    /// the given account. The application account then only needs to read and write data.
    /// </summary>
    /// <param name="schemaOwner">The account that creates tables: the administrator when given, else the application account.</param>
    /// <param name="createDatabase">Create the database if it does not exist.</param>
    /// <param name="applicationServices">
    /// The app's services: the model depends on Identity's options (passkey schema), which the context reads from them.
    /// </param>
    /// <param name="ct">Cancels the work.</param>
    /// <returns>What went wrong, or a successful result with the version.</returns>
    public static async Task<DatabaseProbeResult> PrepareAsync(DatabaseSettings schemaOwner, bool createDatabase,
        IServiceProvider applicationServices, CancellationToken ct = default)
    {
        try
        {
            if (createDatabase) await CreateDatabaseAsync(schemaOwner, ct);
            var options = new DbContextOptionsBuilder<NestSlateDbContext>();
            DependencyInjection.UseNestSlateMySql(options, schemaOwner.ToConnectionString()).UseApplicationServiceProvider(applicationServices);
            await using var db = new NestSlateDbContext(options.Options);
            var version = await db.EnsureMySql84Async(ct);
            await db.Database.MigrateAsync(ct);
            return new DatabaseProbeResult(version, null);
        }
        catch (MySqlException e)
        {
            return new DatabaseProbeResult(null, ErrorCode(e));
        }
    }

    /// <summary>Maps MySQL's error numbers to translation keys; anything else is <c>database.failed</c>.</summary>
    /// <param name="e">The error.</param>
    /// <returns>A key under <c>database.*</c>.</returns>
    public static string ErrorCode(MySqlException e) => e.Number switch
    {
        1042 or 2002 or 2003 or 2005 => "database.unreachable",
        1044 or 1045 => "database.access_denied",
        1049 => "database.unknown_database",
        1142 or 1227 => "database.not_allowed",
        _ => (e.InnerException as MySqlException)?.Number is { } inner and (1042 or 2002 or 2003) ? "database.unreachable" : "database.failed",
    };

    private static async Task CreateDatabaseAsync(DatabaseSettings admin, CancellationToken ct)
    {
        var withoutDatabase = new MySqlConnectionStringBuilder(admin.ToConnectionString()) { Database = "" }.ConnectionString;
        await using var connection = new MySqlConnection(withoutDatabase);
        await connection.OpenAsync(ct);
        var name = admin.Database.Trim().Replace("`", "``", StringComparison.Ordinal);
        await using var command = new MySqlCommand(
            $"CREATE DATABASE IF NOT EXISTS `{name}` CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci", connection);
        await command.ExecuteNonQueryAsync(ct);
    }
}
