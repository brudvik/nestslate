using MySql.Data.MySqlClient;
using NestSlate.Infrastructure.Persistence;
using Testcontainers.MySql;

namespace NestSlate.IntegrationTests;

/// <summary>One throwaway mysql:8.4 container shared by the tests in a class (starting one per test is slow). Requires Docker.</summary>
public sealed class MySqlFixture : IAsyncLifetime
{
    /// <summary>Password of the container's root account, used as the administrator in setup tests.</summary>
    public const string RootPassword = "root-test-only";

    private readonly MySqlContainer _mysql = new MySqlBuilder("mysql:8.4")
        .WithCommand("--character-set-server=utf8mb4", "--collation-server=utf8mb4_0900_ai_ci")
        .WithEnvironment("MYSQL_ROOT_PASSWORD", RootPassword)
        .Build();

    /// <summary>The connection string of the container's test database and account.</summary>
    public string ConnectionString => _mysql.GetConnectionString();

    /// <summary>The container's test database and account as <see cref="DatabaseSettings"/>.</summary>
    /// <returns>Settings for the application account.</returns>
    public DatabaseSettings Settings()
    {
        var b = new MySqlConnectionStringBuilder(ConnectionString);
        return new DatabaseSettings(b.Server, (int)b.Port, b.Database, b.UserID, b.Password);
    }

    /// <summary>Starts the container.</summary>
    public Task InitializeAsync() => _mysql.StartAsync();

    /// <summary>Removes the container.</summary>
    public Task DisposeAsync() => _mysql.DisposeAsync().AsTask();
}
