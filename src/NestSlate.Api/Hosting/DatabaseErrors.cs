using MySql.Data.MySqlClient;
using NestSlate.Api.Auth;
using NestSlate.Infrastructure.Persistence;

namespace NestSlate.Api.Hosting;

/// <summary>
/// Turns a missing or unreachable database into <c>503</c> with a translation key, so the portal can say what is
/// wrong instead of failing with a 500: <c>database.not_configured</c> before first-run setup has saved a database,
/// <c>database.unavailable</c> when the configured server does not answer.
/// </summary>
public static class DatabaseErrors
{
    /// <summary>Adds the middleware; place it before authentication, which may touch the database.</summary>
    /// <param name="app">The application.</param>
    /// <returns>The same application.</returns>
    public static IApplicationBuilder UseDatabaseErrors(this IApplicationBuilder app) => app.Use(async (http, next) =>
    {
        try
        {
            await next(http);
        }
        catch (Exception e) when (!http.Response.HasStarted && Classify(e) is { } code)
        {
            http.RequestServices.GetRequiredService<ILogger<DatabaseConnection>>().LogWarning("Database request failed: {Code}", code);
            http.Response.Clear();
            http.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            await http.Response.WriteAsJsonAsync(new ApiError(code));
        }
    });

    /// <summary>Finds a database problem anywhere in the exception chain.</summary>
    /// <param name="e">The exception.</param>
    /// <returns>The translation key, or <c>null</c> when this is not a database problem.</returns>
    public static string? Classify(Exception e)
    {
        for (Exception? current = e; current is not null; current = current.InnerException)
        {
            if (current is DatabaseNotConfiguredException) return "database.not_configured";
            if (current is MySqlException mysql && DatabaseProbe.ErrorCode(mysql) == "database.unreachable") return "database.unavailable";
        }
        return null;
    }
}
