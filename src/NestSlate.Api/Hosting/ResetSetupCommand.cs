using Microsoft.AspNetCore.Identity;
using NestSlate.Infrastructure.Identity;
using NestSlate.Infrastructure.Persistence;

namespace NestSlate.Api.Hosting;

/// <summary>
/// <c>NestSlate.Api reset-setup [--yes]</c>: removes every site administrator so first-run setup opens again.
/// Called by <c>scripts/reset.ps1</c>. Families, members and displays are kept.
/// </summary>
public static class ResetSetupCommand
{
    /// <summary>The command-line verb.</summary>
    public const string Verb = "reset-setup";

    /// <summary>Runs the reset and returns the process exit code.</summary>
    /// <param name="app">The built application (not started).</param>
    /// <param name="confirmed">Whether <c>--yes</c> was given; without it nothing is deleted.</param>
    /// <returns>0 on success, 1 when not confirmed.</returns>
    public static async Task<int> RunAsync(WebApplication app, bool confirmed)
    {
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
        Console.WriteLine($"Removed {removed.Count} site administrator(s). Start NestSlate and open /setup; the setup code is in the log.");
        return 0;
    }
}
