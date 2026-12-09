using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using NestSlate.Api.Auth;
using NestSlate.Api.Hosting;
using NestSlate.Infrastructure.Identity;
using NestSlate.Infrastructure.Persistence;

namespace NestSlate.Api.Setup;

/// <summary>
/// The first step of first-run setup: which MySQL 8.4 database NestSlate uses. Offered only while no database is
/// configured at all (neither in configuration nor in the setup file), so a database that is down never reopens it.
/// The same access rule as the rest of setup applies: no code from the local network in the first hour, else the code.
/// </summary>
public static class DatabaseSetupEndpoints
{
    /// <summary>Maps <c>/api/setup/database</c> and <c>/api/setup/database/test</c>.</summary>
    /// <param name="app">The route builder.</param>
    public static void MapDatabaseSetupEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/setup/database").RequireRateLimiting(RateLimits.Auth);
        group.MapPost("/test", Test);
        group.MapPost("/", Save);
    }

    /// <summary>Tries the settings with the application account (and the administrator, when given).</summary>
    private static async Task<IResult> Test(DatabaseSetupRequest request, HttpContext http, DatabaseConnection connection,
        SetupState setup, IOptions<SetupOptions> options, TimeProvider time, CancellationToken ct)
    {
        if (Guard(request, http, connection, setup, options.Value, time) is { } refused) return refused;
        var result = await DatabaseProbe.TestAsync(request.HasAdmin ? request.SchemaOwner() : request.ToSettings(), ct);
        return result.Ok ? Results.Ok(new { version = result.Version }) : Failed(result);
    }

    /// <summary>Prepares the database (create when missing with an administrator, migrate), checks the application account, saves.</summary>
    private static async Task<IResult> Save(DatabaseSetupRequest request, HttpContext http, DatabaseConnection connection,
        SetupState setup, IOptions<SetupOptions> options, TimeProvider time, IServiceProvider services, ILogger<SetupState> log,
        CancellationToken ct)
    {
        if (Guard(request, http, connection, setup, options.Value, time) is { } refused) return refused;

        var prepared = await DatabaseProbe.PrepareAsync(request.SchemaOwner(), createDatabase: request.HasAdmin, services, ct);
        if (!prepared.Ok) return Failed(prepared);
        if (request.HasAdmin && await DatabaseProbe.TestAsync(request.ToSettings(), ct) is { Ok: false } app) return Failed(app);

        connection.Save(request.ToSettings());
        await using (var scope = services.CreateAsyncScope())
        {
            await SiteAdminReset.EnsureRolesAsync(scope.ServiceProvider.GetRequiredService<RoleManager<NestSlateRole>>());
        }
        log.LogWarning("First-run setup: database {Database} on MySQL {Version} saved. Next: the site administrator.",
            request.ToSettings().ToString(), prepared.Version);
        return Results.NoContent();
    }

    /// <summary>Refuses when a database is already configured (404), the fields are invalid, or a required code is wrong.</summary>
    private static IResult? Guard(DatabaseSetupRequest request, HttpContext http, DatabaseConnection connection, SetupState setup,
        SetupOptions options, TimeProvider time)
    {
        if (connection.HasSettings) return Results.NotFound();
        if (SetupEndpoints.CodeRequired(http, setup, options, time) && !setup.Matches(request.Code)) return ApiError.BadRequest("setup.invalid_code");
        return request.Validate() is { } invalid ? ApiError.BadRequest(invalid) : null;
    }

    /// <summary>A 400 with the probe's error key; a wrong version also says which version was found.</summary>
    private static IResult Failed(DatabaseProbeResult result) =>
        Results.BadRequest(new { code = result.ErrorCode, version = result.Version });
}
