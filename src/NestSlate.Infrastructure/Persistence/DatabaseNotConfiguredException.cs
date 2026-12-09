namespace NestSlate.Infrastructure.Persistence;

/// <summary>
/// Thrown when something needs the database before first-run setup has configured one. The API turns it into
/// <c>503 { "code": "database.not_configured" }</c>.
/// </summary>
public sealed class DatabaseNotConfiguredException()
    : InvalidOperationException("No database is configured yet. Complete first-run setup or set ConnectionStrings:NestSlate.");
