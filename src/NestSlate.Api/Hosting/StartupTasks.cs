using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NestSlate.Api.Setup;
using NestSlate.Infrastructure.Identity;
using NestSlate.Infrastructure.Persistence;

namespace NestSlate.Api.Hosting;

/// <summary>Work done once at start-up, before the API takes requests.</summary>
public static class StartupTasks
{
    /// <summary>
    /// Without a database: announces first-run setup and returns. With one: refuses anything but MySQL 8.4, migrates in
    /// Development and creates the platform roles. A database that does not answer is logged and the API still starts
    /// (requests get <c>503 database.unavailable</c> until it is back); a wrong version stops the API.
    /// While setup is open the setup code is written to its file and the log; afterwards the file is removed.
    /// </summary>
    /// <param name="app">The built application.</param>
    public static async Task RunAsync(WebApplication app)
    {
        var connection = app.Services.GetRequiredService<DatabaseConnection>();
        var codeFile = app.Services.GetRequiredService<SetupCodeFile>();

        if (!connection.HasSettings)
        {
            AnnounceSetup(app, codeFile, "No database is configured yet.");
            return;
        }

        await using var scope = app.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        try
        {
            var db = services.GetRequiredService<NestSlateDbContext>();
            app.Logger.LogInformation("Connected to MySQL {Version} ({Source})", await db.EnsureMySql84Async(), connection.Source);
            if (app.Environment.IsDevelopment()) await db.Database.MigrateAsync();
            await SiteAdminReset.EnsureRolesAsync(services.GetRequiredService<RoleManager<NestSlateRole>>());
        }
        catch (Exception e) when (DatabaseErrors.Classify(e) is { } code)
        {
            app.Logger.LogError("The database is not available ({Code}). NestSlate starts anyway and answers 503 until it is back.", code);
            return;
        }

        if (await SetupState.IsOpenAsync(services.GetRequiredService<UserManager<NestSlateUser>>()))
        {
            AnnounceSetup(app, codeFile, "The database is ready, but there is no site administrator yet.");
        }
        else
        {
            codeFile.Delete();
        }
    }

    /// <summary>Writes the setup code to its file and tells the log where setup is.</summary>
    private static void AnnounceSetup(WebApplication app, SetupCodeFile codeFile, string reason)
    {
        var code = app.Services.GetRequiredService<SetupState>().Code;
        codeFile.Write(code);
        var portal = app.Configuration["Portal:Url"] ?? "http://localhost:4200";
        app.Logger.LogWarning(
            "{Reason} First-run setup is open at {Url}/setup. From this machine or the local network no code is needed " +
            "during the first hour; otherwise use setup code {SetupCode} (also in {CodeFile}).",
            reason, portal, code, codeFile.DisplayPath);
    }
}
