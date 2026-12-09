using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NestSlate.Infrastructure.Identity;
using NestSlate.Infrastructure.Persistence;

namespace NestSlate.IntegrationTests;

/// <summary>The database step of first-run setup against a real MySQL 8.4: what is accepted and what each failure says.</summary>
/// <param name="mysql">The shared container.</param>
public sealed class MySqlDatabaseProbeTests(MySqlFixture mysql) : IClassFixture<MySqlFixture>
{
    /// <summary>Correct settings report the 8.4 version.</summary>
    [Fact]
    public async Task Correct_settings_report_mysql_84()
    {
        var result = await DatabaseProbe.TestAsync(mysql.Settings());
        Assert.True(result.Ok);
        Assert.StartsWith("8.4.", result.Version);
    }

    /// <summary>A wrong password says access denied, never more.</summary>
    [Fact]
    public async Task Wrong_password_is_access_denied() =>
        Assert.Equal("database.access_denied", (await DatabaseProbe.TestAsync(mysql.Settings() with { Password = "wrong" })).ErrorCode);

    /// <summary>A database that does not exist is named as such.</summary>
    [Fact]
    public async Task Missing_database_is_reported()
    {
        var result = await DatabaseProbe.TestAsync(mysql.Settings().WithAccount("root", MySqlFixture.RootPassword) with { Database = "nope" });
        Assert.Equal("database.unknown_database", result.ErrorCode);
    }

    /// <summary>A port where nothing listens is unreachable.</summary>
    [Fact]
    public async Task Closed_port_is_unreachable() =>
        Assert.Equal("database.unreachable", (await DatabaseProbe.TestAsync(mysql.Settings() with { Host = "127.0.0.1", Port = 1 })).ErrorCode);

    /// <summary>With an administrator account a missing database is created with every table.</summary>
    [Fact]
    public async Task Administrator_creates_database_and_tables()
    {
        var admin = mysql.Settings().WithAccount("root", MySqlFixture.RootPassword) with { Database = "nestslate_setup" };
        var configuration = new ConfigurationBuilder().Build();
        var services = new ServiceCollection().AddLogging().AddNestSlateIdentity(configuration).BuildServiceProvider();
        var result = await DatabaseProbe.PrepareAsync(admin, createDatabase: true, services);

        Assert.True(result.Ok, result.ErrorCode);
        Assert.True((await DatabaseProbe.TestAsync(admin)).Ok);
        Assert.True((await DatabaseProbe.PrepareAsync(admin, createDatabase: true, services)).Ok); // running it again is harmless
    }
}
