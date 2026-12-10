using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MySql.Data.MySqlClient;
using NestSlate.Application.Abstractions;
using NestSlate.Infrastructure.Email;
using NestSlate.Infrastructure.Persistence;
using NestSlate.Infrastructure.Security;

namespace NestSlate.Infrastructure;

/// <summary>Registers the infrastructure layer: database, secrets and e-mail. Identity is added separately by the API.</summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registers the database (from configuration or the first-run setup file), Data Protection, the secret protector
    /// and the e-mail sender. Starts without a database: <see cref="DatabaseConnection.IsConfigured"/> says whether one is set.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">
    /// Reads <c>ConnectionStrings:NestSlate</c>, <c>NestSlate:DataPath</c>, <c>DataProtection:*</c> and <c>Email:*</c>.
    /// </param>
    /// <returns>The same service collection.</returns>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var dataPath = DataPath(configuration);
        services.AddNestSlateDataProtection(configuration, dataPath);
        services.AddSingleton<ISecretProtector, DataProtectionSecretProtector>();
        services.AddSingleton(new Updates.UpdateFiles(dataPath));
        services.AddSingleton<IUpdateChannel, Updates.UpdateChannel>();
        services.AddSingleton<IPhotoStore>(new Photos.FilePhotoStore(Path.Combine(dataPath, "photos")));
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton(sp => new SmartHome.HomeyCloud(SmartHome.SmartHomeHttp.Create(), sp.GetRequiredService<IServiceScopeFactory>()));
        services.AddSingleton<ISmartHomeGateway>(sp => new SmartHome.SmartHomeGateway(SmartHome.SmartHomeHttp.Create(), sp.GetRequiredService<TimeProvider>(),
            sp.GetRequiredService<SmartHome.HomeyCloud>()));
        services.AddSingleton(sp => new DatabaseSettingsStore(Path.Combine(dataPath, "database.json"), sp.GetRequiredService<ISecretProtector>()));
        services.AddSingleton(sp => new DatabaseConnection(configuration.GetConnectionString("NestSlate"),
            sp.GetRequiredService<DatabaseSettingsStore>(), sp.GetRequiredService<ILogger<DatabaseConnection>>()));

        // The options are built per scope, so a database saved in first-run setup is used by the next request.
        services.AddDbContext<NestSlateDbContext>((sp, o) => UseNestSlateMySql(o,
            sp.GetRequiredService<DatabaseConnection>().Current ?? throw new DatabaseNotConfiguredException()));
        services.AddScoped<INestSlateDb>(sp => sp.GetRequiredService<NestSlateDbContext>());
        services.AddScoped<IPeopleDirectory, Identity.PeopleDirectory>();
        services.AddScoped<IEmailSender, SmtpEmailSender>();
        return services;
    }

    /// <summary>
    /// NestSlate's data folder (database settings, Data Protection keys): <c>NestSlate:DataPath</c>, relative to the
    /// content root, default <c>App_Data</c>. The API and the workers must point at the same folder.
    /// </summary>
    /// <param name="configuration">The configuration (the host puts the content root in <c>contentRoot</c>).</param>
    /// <returns>The full path.</returns>
    public static string DataPath(IConfiguration configuration) => Path.GetFullPath(Path.Combine(
        configuration["contentRoot"] ?? AppContext.BaseDirectory, configuration["NestSlate:DataPath"] ?? "App_Data"));

    /// <summary>
    /// Data Protection keys on disk in <c>DataProtection:KeyPath</c> (default <c>{DataPath}/keys</c>), protected with
    /// machine-wide DPAPI on Windows so the API and the workers on the same server can both read them.
    /// </summary>
    private static void AddNestSlateDataProtection(this IServiceCollection services, IConfiguration configuration, string dataPath)
    {
        var keyPath = configuration["DataProtection:KeyPath"] is { Length: > 0 } configured ? configured : Path.Combine(dataPath, "keys");
        var dataProtection = services.AddDataProtection().SetApplicationName("NestSlate").PersistKeysToFileSystem(new DirectoryInfo(keyPath));
        if (OperatingSystem.IsWindows() && configuration.GetValue("DataProtection:Dpapi", true))
        {
            dataProtection.ProtectKeysWithDpapi(protectToLocalMachine: true);
        }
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
