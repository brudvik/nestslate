using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MySql.Data.MySqlClient;
using NestSlate.Application.Abstractions;
using NestSlate.Infrastructure.Persistence;

namespace NestSlate.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("NestSlate")
            ?? throw new InvalidOperationException("ConnectionStrings:NestSlate is missing.");

        services.AddDbContext<NestSlateDbContext>(o => UseNestSlateMySql(o, connectionString));
        services.AddScoped<INestSlateDb>(sp => sp.GetRequiredService<NestSlateDbContext>());
        return services;
    }

    /// <summary>MySQL 8.4 through Oracle's MySql.EntityFrameworkCore. Shared by the app, design-time tools and tests.</summary>
    public static DbContextOptionsBuilder UseNestSlateMySql(DbContextOptionsBuilder options, string connectionString)
        => options.UseMySQL(WithCharset(connectionString), m => m.MigrationsHistoryTable("__EFMigrationsHistory").MaxBatchSize(1000));

    /// <summary>
    /// Always negotiate utf8mb4 explicitly: with a server collation id above 255 MySql.Data otherwise derives a wrong
    /// client charset from the handshake (found in Mimir).
    /// </summary>
    public static string WithCharset(string connectionString) =>
        new MySqlConnectionStringBuilder(connectionString) { CharacterSet = "utf8mb4" }.ConnectionString;
}
