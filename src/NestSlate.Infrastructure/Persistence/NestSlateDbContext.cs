using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Domain.Devices;
using NestSlate.Domain.Families;

namespace NestSlate.Infrastructure.Persistence;

public sealed class NestSlateDbContext(DbContextOptions<NestSlateDbContext> options) : DbContext(options), INestSlateDb
{
    public DbSet<Family> Families => Set<Family>();
    public DbSet<Device> Devices => Set<Device>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Every Guid is a UUIDv7 stored as BINARY(16), big-endian. Character set and collation come from the database
        // (utf8mb4 / utf8mb4_0900_ai_ci, created by deploy/mysql/init locally and by the DBA on the server).
        configurationBuilder.Properties<Guid>().HaveConversion<GuidToBinaryConverter>().HaveColumnType("binary(16)");
        configurationBuilder.Properties<DateTime>().HaveColumnType("datetime(6)");
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
        => modelBuilder.ApplyConfigurationsFromAssembly(typeof(NestSlateDbContext).Assembly);
}
