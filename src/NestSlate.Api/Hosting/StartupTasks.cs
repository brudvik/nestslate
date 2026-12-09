using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NestSlate.Infrastructure.Identity;
using NestSlate.Infrastructure.Persistence;

namespace NestSlate.Api.Hosting;

/// <summary>Work done once at start-up, before the API takes requests.</summary>
public static class StartupTasks
{
    /// <summary>
    /// Refuses anything but MySQL 8.4, migrates in Development, creates the platform roles and, while first-run setup is
    /// open, writes the setup code to the log.
    /// </summary>
    /// <param name="app">The built application.</param>
    public static async Task RunAsync(WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var db = services.GetRequiredService<NestSlateDbContext>();

        var version = await db.EnsureMySql84Async();
        app.Logger.LogInformation("Connected to MySQL {Version}", version);
        if (app.Environment.IsDevelopment()) await db.Database.MigrateAsync();

        await SiteAdminReset.EnsureRolesAsync(services.GetRequiredService<RoleManager<NestSlateRole>>());

        if (await SetupState.IsOpenAsync(services.GetRequiredService<UserManager<NestSlateUser>>()))
        {
            var code = services.GetRequiredService<SetupState>().Code;
            var portal = app.Configuration["Portal:Url"] ?? "http://localhost:4200";
            app.Logger.LogWarning(
                "First-run setup is open. Create the site administrator at {Url}/setup with setup code {SetupCode}",
                portal, code);
        }
    }
}
