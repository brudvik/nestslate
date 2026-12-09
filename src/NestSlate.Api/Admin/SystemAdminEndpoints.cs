using System.Diagnostics;
using System.Reflection;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NestSlate.Api.Auth;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Platform;
using NestSlate.Infrastructure.Identity;
using NestSlate.Infrastructure.Persistence;

namespace NestSlate.Api.Admin;

/// <summary>The database as NestSlate Admin shows it.</summary>
/// <param name="Version">The MySQL server version.</param>
/// <param name="Target">Account, host and database, without the password.</param>
/// <param name="FromConfiguration">Whether the connection comes from configuration rather than setup.</param>
/// <param name="Pending">Migrations not yet applied: tables the running version needs.</param>
public sealed record DatabaseOverview(string Version, string Target, bool FromConfiguration, IReadOnlyList<string> Pending);

/// <summary>NestSlate Admin's overview: the installation, the database and usage in numbers.</summary>
/// <param name="Version">NestSlate's version.</param>
/// <param name="Runtime">The .NET runtime.</param>
/// <param name="StartedAtUtc">When the API started.</param>
/// <param name="Database">The database.</param>
/// <param name="Users">Accounts.</param>
/// <param name="Counts">Families, displays, boards and sources; <c>null</c> while migrations are pending, since tables may be missing.</param>
public sealed record SystemOverview(string Version, string Runtime, DateTime StartedAtUtc, DatabaseOverview Database, int Users, PlatformCounts? Counts);

/// <summary>Brings the database up to date.</summary>
/// <param name="AdminUserName">A MySQL account allowed to change tables; empty uses the application's own account.</param>
/// <param name="AdminPassword">Its password. Used once, never stored or logged.</param>
public sealed record MigrateRequest(string? AdminUserName, string? AdminPassword);

/// <summary>
/// NestSlate Admin › Overview (site administrator only): what runs, whether the database is up to date, and how the
/// installation is used, in numbers that never reveal anything inside a family. A new version may need new tables;
/// on servers where the application account cannot change tables, the site administrator applies them here with a
/// database administrator account that is used once and never stored, as in first-run setup.
/// </summary>
public static class SystemAdminEndpoints
{
    /// <summary>Maps <c>/api/admin/system</c>.</summary>
    /// <param name="app">The route builder.</param>
    public static void MapSystemAdminEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/admin/system").RequireAuthorization(AuthClaims.SiteAdminPolicy);
        group.MapGet("/", Overview);
        group.MapPost("/migrate", Migrate);
    }

    /// <summary>Collects the overview.</summary>
    private static async Task<SystemOverview> Overview(NestSlateDbContext db, DatabaseConnection connection, UserManager<NestSlateUser> users,
        IDispatcher dispatcher, CancellationToken ct)
    {
        var database = new DatabaseOverview(
            await db.EnsureMySql84Async(ct),
            DatabaseSettings.FromConnectionString(connection.Current!).ToString(),
            connection.Source == DatabaseSource.Configuration,
            [.. await db.Database.GetPendingMigrationsAsync(ct)]);
        return new SystemOverview(
            Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "0.0.0",
            System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
            Process.GetCurrentProcess().StartTime.ToUniversalTime(),
            database,
            await users.Users.CountAsync(ct),
            database.Pending.Count == 0 ? await dispatcher.Query<GetPlatformCounts, PlatformCounts>(new GetPlatformCounts(), ct) : null);
    }

    /// <summary>Applies pending migrations with the given account (or the application's), then checks the result.</summary>
    private static async Task<IResult> Migrate(MigrateRequest r, ClaimsPrincipal principal, DatabaseConnection connection, IServiceProvider services,
        ILogger<MigrateRequest> log, CancellationToken ct)
    {
        var settings = DatabaseSettings.FromConnectionString(connection.Current!);
        var owner = string.IsNullOrWhiteSpace(r.AdminUserName) ? settings : settings.WithAccount(r.AdminUserName.Trim(), r.AdminPassword ?? "");
        var result = await DatabaseProbe.PrepareAsync(owner, createDatabase: false, services, ct);
        if (!result.Ok) return ApiError.BadRequest(result.ErrorCode!);
        // Who and which account, never the password.
        log.LogWarning("Site administrator {UserId} brought the database up to date as {Account}.", principal.UserId(), owner.UserName);
        return Results.NoContent();
    }
}
