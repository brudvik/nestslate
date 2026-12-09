using MySql.Data.MySqlClient;

namespace NestSlate.Infrastructure.Persistence;

/// <summary>
/// How NestSlate reaches its MySQL 8.4 database, as entered in first-run setup. Stored by
/// <see cref="DatabaseSettingsStore"/> with the password encrypted.
/// </summary>
/// <param name="Host">Server host name or IP address.</param>
/// <param name="Port">TCP port (3306 by default; 3308 on a server that also runs 5.7).</param>
/// <param name="Database">Database (schema) name.</param>
/// <param name="UserName">The application's MySQL account.</param>
/// <param name="Password">The account's password, in clear text only in memory.</param>
public sealed record DatabaseSettings(string Host, int Port, string Database, string UserName, string Password)
{
    /// <summary>The connection string for these settings: utf8mb4, short connect timeout, TLS when the server offers it.</summary>
    /// <returns>A MySql.Data connection string.</returns>
    public string ToConnectionString() => new MySqlConnectionStringBuilder
    {
        Server = Host.Trim(),
        Port = (uint)Port,
        Database = Database.Trim(),
        UserID = UserName.Trim(),
        Password = Password,
        CharacterSet = "utf8mb4",
        ConnectionTimeout = 10,
        SslMode = MySqlSslMode.Preferred,
    }.ConnectionString;

    /// <summary>The same settings with another account, for example the administrator used once to create tables.</summary>
    /// <param name="userName">The other account.</param>
    /// <param name="password">Its password.</param>
    /// <returns>A copy with the account replaced.</returns>
    public DatabaseSettings WithAccount(string userName, string password) => this with { UserName = userName, Password = password };

    /// <summary>Reads settings back from a connection string (from configuration or the saved settings).</summary>
    /// <param name="connectionString">A MySQL connection string.</param>
    /// <returns>The settings.</returns>
    public static DatabaseSettings FromConnectionString(string connectionString)
    {
        var b = new MySqlConnectionStringBuilder(connectionString);
        return new DatabaseSettings(b.Server, (int)b.Port, b.Database, b.UserID, b.Password);
    }

    /// <summary>Text with the password removed, safe to log or show.</summary>
    /// <returns>For example <c>nestslate_app@db.local:3306/nestslate</c>.</returns>
    public override string ToString() => $"{UserName}@{Host}:{Port}/{Database}";
}
