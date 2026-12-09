using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NestSlate.Infrastructure.Identity;
using NestSlate.Domain.Devices;
using NestSlate.Domain.Families;
using NestSlate.Infrastructure;
using NestSlate.Infrastructure.Persistence;
using Testcontainers.MySql;

namespace NestSlate.IntegrationTests;

/// <summary>Runs against a throwaway mysql:8.4 container: version guard, migrations and round-trips. Requires Docker.</summary>
public sealed class MySqlTests : IAsyncLifetime
{
    private readonly MySqlContainer _mysql = new MySqlBuilder("mysql:8.4")
        .WithCommand("--character-set-server=utf8mb4", "--collation-server=utf8mb4_0900_ai_ci")
        .Build();

    /// <summary>Starts the container.</summary>
    public Task InitializeAsync() => _mysql.StartAsync();

    /// <summary>Removes the container.</summary>
    public Task DisposeAsync() => _mysql.DisposeAsync().AsTask();

    /// <summary>Builds the context the way the API does (with Identity's options), so the model is the real one.</summary>
    private NestSlateDbContext NewContext()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:NestSlate"] = _mysql.GetConnectionString() })
            .Build();
        var services = new ServiceCollection().AddLogging();
        services.AddInfrastructure(configuration);
        services.AddNestSlateIdentity(configuration);
        return services.BuildServiceProvider().CreateScope().ServiceProvider.GetRequiredService<NestSlateDbContext>();
    }

    [Fact]
    /// <summary>Big-endian storage keeps UUIDv7 values in creation order.</summary>
    public void Guid_binary_is_big_endian_so_uuidv7_sorts_by_time()
    {
        var first = Guid.CreateVersion7(DateTimeOffset.UnixEpoch.AddDays(1));
        var later = Guid.CreateVersion7(DateTimeOffset.UnixEpoch.AddDays(2));

        Assert.True(GuidBinary.ToBinary(first).AsSpan().SequenceCompareTo(GuidBinary.ToBinary(later)) < 0);
        Assert.Equal(first, GuidBinary.FromBinary(GuidBinary.ToBinary(first)));
    }

    [Fact]
    /// <summary>The guard accepts 8.4 and every migration applies.</summary>
    public async Task Version_guard_accepts_8_4_and_migrations_apply()
    {
        await using var db = NewContext();

        var version = await db.EnsureMySql84Async();
        await db.Database.MigrateAsync();

        Assert.StartsWith("8.4.", version);
    }

    [Fact]
    /// <summary>A revoked device is stored and read back with its UUIDv7 id intact.</summary>
    public async Task Revoked_device_round_trips()
    {
        await using (var db = NewContext())
        {
            await db.Database.MigrateAsync();
            var family = new Family("Familien Berg", Guid.NewGuid());
            var device = new Device(family.Id, Guid.NewGuid(), "Gang 1. etg", new byte[32], Guid.NewGuid(), DateTime.UtcNow);
            device.Revoke(Guid.NewGuid(), DateTime.UtcNow);
            db.AddRange(family, device);
            await db.SaveChangesAsync();
        }

        await using var read = NewContext();
        var stored = await read.Devices.SingleAsync();
        Assert.NotNull(stored.RevokedAtUtc);
        Assert.Equal(7, stored.Id.Version);
    }
}
