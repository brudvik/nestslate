using Microsoft.AspNetCore.Identity;
using NestSlate.Infrastructure.Identity;
using NestSlate.Infrastructure.Persistence;

namespace NestSlate.Api.Hosting;

/// <summary>
/// <c>NestSlate.Api reset-setup [--database] [--yes]</c>: removes every site administrator so first-run setup opens
/// again. With <c>--database</c> it instead forgets the database saved by setup (the database itself is untouched),
/// so setup starts from the database step. Called by <c>scripts/reset.ps1</c>. Families, members and displays are kept.
/// </summary>
public static class ResetSetupCommand
{
    /// <summary>The command-line verb.</summary>
    public const string Verb = "reset-setup";

    /// <summary>Runs the reset and returns the process exit code.</summary>
    /// <param name="app">The built application (not started).</param>
    /// <param name="confirmed">Whether <c>--yes</c> was given; without it nothing is deleted.</param>
    /// <param name="database">Whether <c>--database</c> was given: forget the database settings instead.</param>
    /// <returns>0 on success, 1 when not confirmed or there is nothing to reset.</returns>
    public static async Task<int> RunAsync(WebApplication app, bool confirmed, bool database)
    {
        var connection = app.Services.GetRequiredService<DatabaseConnection>();
        if (database) return ForgetDatabase(app, connection, confirmed);
        if (!connection.HasSettings)
        {
            Console.WriteLine("No database is configured, so setup is already open.");
            return 1;
        }

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<NestSlateDbContext>();
        var version = await db.EnsureMySql84Async();
        var count = await SiteAdminReset.CountAsync(db);
        Console.WriteLine($"MySQL {version}: {count} site administrator(s) found.");
        if (!confirmed)
        {
            Console.WriteLine("Nothing deleted. Run again with --yes to remove them and reopen first-run setup.");
            return 1;
        }

        var removed = await SiteAdminReset.RunAsync(scope.ServiceProvider.GetRequiredService<UserManager<NestSlateUser>>());
        Console.WriteLine($"Removed {removed.Count} site administrator(s). Restart NestSlate and open /setup.");
        return 0;
    }

    /// <summary>Deletes <c>database.json</c>; refuses when the connection comes from configuration.</summary>
    private static int ForgetDatabase(WebApplication app, DatabaseConnection connection, bool confirmed)
    {
        var store = app.Services.GetRequiredService<DatabaseSettingsStore>();
        if (connection.Source == DatabaseSource.Configuration)
        {
            Console.WriteLine("The database is set in configuration (ConnectionStrings:NestSlate); remove it there instead.");
            return 1;
        }
        if (connection.Source == DatabaseSource.None)
        {
            Console.WriteLine("No database settings are saved.");
            return 1;
        }
        if (!confirmed)
        {
            Console.WriteLine($"Nothing deleted. Run again with --yes to forget the database settings in {store.FilePath}.");
            return 1;
        }
        store.Delete();
        Console.WriteLine("Database settings forgotten (the database itself is untouched). Restart NestSlate and open /setup.");
        return 0;
    }
}
