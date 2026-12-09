using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MySql.Data.MySqlClient;
using NestSlate.Application.Abstractions;
using NestSlate.Infrastructure.Email;
using NestSlate.Infrastructure.Persistence;
using NestSlate.Infrastructure.Security;

namespace NestSlate.Infrastructure;

/// <summary>Registers the infrastructure layer: database, secrets and e-mail. Identity is added separately by the API.</summary>
public static class DependencyInjection
{
    /// <summary>Registers the database context, the secret protector and the e-mail sender.</summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">Reads <c>ConnectionStrings:NestSlate</c> and <c>Email:*</c>.</param>
    /// <returns>The same service collection.</returns>
    /// <exception cref="InvalidOperationException">The connection string is missing.</exception>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("NestSlate")
            ?? throw new InvalidOperationException("ConnectionStrings:NestSlate is missing.");

        services.AddDbContext<NestSlateDbContext>(o => UseNestSlateMySql(o, connectionString));
        services.AddScoped<INestSlateDb>(sp => sp.GetRequiredService<NestSlateDbContext>());
        services.AddDataProtection();
        services.AddSingleton<ISecretProtector, DataProtectionSecretProtector>();
        services.AddScoped<IEmailSender, SmtpEmailSender>();
        return services;
    }

    /// <summary>MySQL 8.4 through Oracle's MySql.EntityFrameworkCore. Shared by the app, design-time tools and tests.</summary>
    /// <param name="options">The options builder to configure.</param>
    /// <param name="connectionString">The MySQL connection string.</param>
    /// <returns>The same options builder.</returns>
    public static DbContextOptionsBuilder UseNestSlateMySql(DbContextOptionsBuilder options, string connectionString)
        => options.UseMySQL(WithCharset(connectionString), m => m.MigrationsHistoryTable("__EFMigrationsHistory").MaxBatchSize(1000));

    /// <summary>
    /// Always negotiate utf8mb4 explicitly: with a server collation id above 255 MySql.Data otherwise derives a wrong
    /// client charset from the handshake (found in Mimir).
    /// </summary>
    /// <param name="connectionString">The connection string as configured.</param>
    /// <returns>The connection string with <c>CharacterSet=utf8mb4</c>.</returns>
    public static string WithCharset(string connectionString) =>
        new MySqlConnectionStringBuilder(connectionString) { CharacterSet = "utf8mb4" }.ConnectionString;
}
