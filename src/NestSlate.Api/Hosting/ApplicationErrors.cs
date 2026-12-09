using NestSlate.Api.Auth;
using NestSlate.Application.Abstractions;
using NestSlate.Domain.Common;

namespace NestSlate.Api.Hosting;

/// <summary>
/// Turns the application's and domain's errors into responses with translation keys: a broken business rule is
/// <c>400</c>, not allowed is <c>403 access.denied</c>, not found (or not yours) is <c>404</c>.
/// </summary>
public static class ApplicationErrors
{
    /// <summary>Adds the middleware; place it after authentication, before the endpoints.</summary>
    /// <param name="app">The application.</param>
    /// <returns>The same application.</returns>
    public static IApplicationBuilder UseApplicationErrors(this IApplicationBuilder app) => app.Use(async (http, next) =>
    {
        try
        {
            await next(http);
        }
        catch (Exception e) when (!http.Response.HasStarted && Map(e) is { } mapped)
        {
            http.Response.Clear();
            http.Response.StatusCode = mapped.Status;
            await http.Response.WriteAsJsonAsync(new ApiError(mapped.Code));
        }
    });

    /// <summary>The status code and translation key for an exception, or <c>null</c> when it is not one of ours.</summary>
    /// <param name="e">The exception.</param>
    /// <returns>Status and key.</returns>
    public static (int Status, string Code)? Map(Exception e) => e switch
    {
        DomainException d => (StatusCodes.Status400BadRequest, d.Code),
        AccessDeniedException => (StatusCodes.Status403Forbidden, "access.denied"),
        NotFoundException n => (StatusCodes.Status404NotFound, n.Code),
        _ => null,
    };
}
