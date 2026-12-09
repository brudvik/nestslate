namespace NestSlate.Api.Auth;

/// <summary>
/// An error the client shows to the person. <see cref="Code"/> is a translation key (for example
/// <c>auth.invalid_code</c>), never display text, so the Angular apps can show it in the person's language.
/// </summary>
/// <param name="Code">Translation key of the error.</param>
public sealed record ApiError(string Code)
{
    /// <summary>A 400 response carrying the error key.</summary>
    /// <param name="code">Translation key of the error.</param>
    /// <returns>The HTTP result.</returns>
    public static IResult BadRequest(string code) => Results.BadRequest(new ApiError(code));

    /// <summary>A 404 response carrying the error key.</summary>
    /// <param name="code">Translation key of the error.</param>
    /// <returns>The HTTP result.</returns>
    public static IResult NotFound(string code) => Results.NotFound(new ApiError(code));

    /// <summary>A response with any status carrying the error key.</summary>
    /// <param name="status">The HTTP status.</param>
    /// <param name="code">Translation key of the error.</param>
    /// <returns>The HTTP result.</returns>
    public static IResult Status(int status, string code) => Results.Json(new ApiError(code), statusCode: status);
}
