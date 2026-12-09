using Microsoft.Extensions.Logging.Abstractions;
using NestSlate.Application.Abstractions;
using NestSlate.Infrastructure.Persistence;

namespace NestSlate.IntegrationTests;

/// <summary>Where the connection string comes from, and how the setup file stores it.</summary>
public sealed class DatabaseConnectionTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "nestslate-tests", Guid.NewGuid().ToString("N"));
    private string FilePath => Path.Combine(_folder, "database.json");
    private DatabaseSettingsStore Store => new(FilePath, new ReversingProtector());

    private static readonly DatabaseSettings Settings = new("db.local", 3306, "nestslate", "nestslate_app", "s3cret-pass");

    /// <summary>The password is never stored in clear text, and reads back unchanged.</summary>
    [Fact]
    public void The_file_holds_the_password_only_encrypted()
    {
        Store.Save(Settings);
        Assert.DoesNotContain("s3cret-pass", File.ReadAllText(FilePath), StringComparison.Ordinal);
        Assert.Equal(Settings, Store.Load());
    }

    /// <summary>Nothing configured means setup asks for a database.</summary>
    [Fact]
    public void Without_settings_nothing_is_configured()
    {
        var connection = new DatabaseConnection(null, Store, NullLogger<DatabaseConnection>.Instance);
        Assert.False(connection.HasSettings);
        Assert.Equal(DatabaseSource.None, connection.Source);
        Assert.Null(connection.Current);
    }

    /// <summary>Saving from setup is used at once, and another process sees the file too.</summary>
    [Fact]
    public void Saved_settings_are_used_at_once_and_seen_by_other_readers()
    {
        var api = new DatabaseConnection("", Store, NullLogger<DatabaseConnection>.Instance);
        var workers = new DatabaseConnection(null, Store, NullLogger<DatabaseConnection>.Instance);
        Assert.Null(workers.Current);

        api.Save(Settings);

        Assert.Equal(DatabaseSource.SetupFile, api.Source);
        Assert.Contains("db.local", api.Current, StringComparison.Ordinal);
        Assert.Equal(api.Current, workers.Current);
    }

    /// <summary>A connection string in configuration wins and cannot be changed by setup.</summary>
    [Fact]
    public void Configuration_wins_and_is_read_only()
    {
        var connection = new DatabaseConnection("Server=configured", Store, NullLogger<DatabaseConnection>.Instance);
        Assert.Equal(DatabaseSource.Configuration, connection.Source);
        Assert.Throws<InvalidOperationException>(() => connection.Save(Settings));
    }

    /// <summary>A file that cannot be read still counts as settings, so setup does not reopen.</summary>
    [Fact]
    public void A_broken_file_does_not_reopen_setup()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(FilePath, "{ not json");
        var connection = new DatabaseConnection(null, Store, NullLogger<DatabaseConnection>.Instance);
        Assert.True(connection.HasSettings);
        Assert.False(connection.IsConfigured);
    }

    /// <summary>Removes the temporary folder.</summary>
    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
    }

    /// <summary>A stand-in for Data Protection that visibly changes the text.</summary>
    private sealed class ReversingProtector : ISecretProtector
    {
        public string Protect(string purpose, string secret) => purpose + ":" + new string(secret.Reverse().ToArray());

        public string Unprotect(string purpose, string protectedSecret) => new(protectedSecret[(purpose.Length + 1)..].Reverse().ToArray());
    }
}
