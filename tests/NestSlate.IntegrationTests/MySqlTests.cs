using Microsoft.EntityFrameworkCore;
using NestSlate.Domain.Devices;
using NestSlate.Domain.Families;
using NestSlate.Infrastructure;
using NestSlate.Infrastructure.Persistence;
using Testcontainers.MySql;

namespace NestSlate.IntegrationTests;

/// <summary>Runs against a throwaway mysql:8.4 container. Requires Docker.</summary>
public sealed class MySqlTests : IAsyncLifetime
{
    private readonly MySqlContainer _mysql = new MySqlBuilder("mysql:8.4")
        .WithCommand("--character-set-server=utf8mb4", "--collation-server=utf8mb4_0900_ai_ci")
        .Build();

    public Task InitializeAsync() => _mysql.StartAsync();

    public Task DisposeAsync() => _mysql.DisposeAsync().AsTask();

    private NestSlateDbContext NewContext()
    {
        var options = new DbContextOptionsBuilder<NestSlateDbContext>();
        DependencyInjection.UseNestSlateMySql(options, _mysql.GetConnectionString());
        return new NestSlateDbContext(options.Options);
    }

    [Fact]
    public void Guid_binary_is_big_endian_so_uuidv7_sorts_by_time()
    {
        var first = Guid.CreateVersion7(DateTimeOffset.UnixEpoch.AddDays(1));
        var later = Guid.CreateVersion7(DateTimeOffset.UnixEpoch.AddDays(2));

        Assert.True(GuidBinary.ToBinary(first).AsSpan().SequenceCompareTo(GuidBinary.ToBinary(later)) < 0);
        Assert.Equal(first, GuidBinary.FromBinary(GuidBinary.ToBinary(first)));
    }

    [Fact]
    public async Task Version_guard_accepts_8_4_and_migrations_apply()
    {
        await using var db = NewContext();

        var version = await db.EnsureMySql84Async();
        await db.Database.MigrateAsync();

        Assert.StartsWith("8.4.", version);
    }

    [Fact]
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
