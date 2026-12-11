using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Domain.Dashboards;
using NestSlate.Domain.Devices;
using NestSlate.Domain.Families;
using NestSlate.Domain.Invitations;
using NestSlate.Domain.Lists;
using NestSlate.Domain.Meals;
using NestSlate.Domain.Messages;
using NestSlate.Domain.Occasions;
using NestSlate.Domain.Pairing;
using NestSlate.Domain.Photos;
using NestSlate.Domain.SmartHome;
using NestSlate.Domain.Platform;
using NestSlate.Domain.Sources;
using NestSlate.Infrastructure.Identity;

namespace NestSlate.Infrastructure.Persistence;

/// <summary>
/// The NestSlate database: ASP.NET Core Identity's tables (accounts, roles, passkeys) and the domain's write model.
/// MySQL 8.4 through Oracle's provider; see <see cref="DependencyInjection.UseNestSlateMySql"/>.
/// </summary>
/// <param name="options">Provider and connection, set up by <see cref="DependencyInjection.AddInfrastructure"/>.</param>
public sealed class NestSlateDbContext(DbContextOptions<NestSlateDbContext> options)
    : IdentityDbContext<NestSlateUser, NestSlateRole, Guid>(options), INestSlateDb
{
    /// <inheritdoc />
    public DbSet<Family> Families => Set<Family>();

    /// <inheritdoc />
    public DbSet<Device> Devices => Set<Device>();

    /// <inheritdoc />
    public DbSet<EmailSettings> EmailSettings => Set<EmailSettings>();

    /// <inheritdoc />
    public DbSet<FamilyMember> FamilyMembers => Set<FamilyMember>();

    /// <inheritdoc />
    public DbSet<Invitation> Invitations => Set<Invitation>();

    /// <inheritdoc />
    public DbSet<PairingSession> PairingSessions => Set<PairingSession>();

    /// <inheritdoc />
    public DbSet<Dashboard> Dashboards => Set<Dashboard>();

    /// <inheritdoc />
    public DbSet<SourceSettings> SourceSettings => Set<SourceSettings>();

    /// <inheritdoc />
    public DbSet<FamilySource> FamilySources => Set<FamilySource>();

    /// <inheritdoc />
    public DbSet<SourceSnapshot> SourceSnapshots => Set<SourceSnapshot>();

    /// <inheritdoc />
    public DbSet<FamilyMessage> FamilyMessages => Set<FamilyMessage>();

    /// <inheritdoc />
    public DbSet<Occasion> Occasions => Set<Occasion>();

    /// <inheritdoc />
    public DbSet<FamilyList> FamilyLists => Set<FamilyList>();

    /// <inheritdoc />
    public DbSet<ListItem> ListItems => Set<ListItem>();

    /// <inheritdoc />
    public DbSet<FamilyPhoto> FamilyPhotos => Set<FamilyPhoto>();

    /// <inheritdoc />
    public DbSet<StarAward> StarAwards => Set<StarAward>();

    /// <inheritdoc />
    public DbSet<SmartHomeConnection> SmartHomeConnections => Set<SmartHomeConnection>();

    /// <inheritdoc />
    public DbSet<MessageHook> MessageHooks => Set<MessageHook>();

    /// <inheritdoc />
    public DbSet<Meal> Meals => Set<Meal>();

    /// <summary>
    /// Every Guid is a UUIDv7 stored as BINARY(16), big-endian; every DateTime is DATETIME(6) in UTC and read back as UTC (<see cref="UtcDateTimeConverter"/>). Character set and
    /// collation come from the database (utf8mb4 / utf8mb4_0900_ai_ci).
    /// </summary>
    /// <param name="configurationBuilder">The model conventions.</param>
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<Guid>().HaveConversion<GuidToBinaryConverter>().HaveColumnType("binary(16)");
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>().HaveColumnType("datetime(6)");
    }

    /// <summary>
    /// Builds Identity's model (passkey data as a JSON column, see <see cref="PasskeyDataJson"/>), then applies every
    /// <c>IEntityTypeConfiguration</c> in this assembly.
    /// </summary>
    /// <param name="builder">The model builder.</param>
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Ignore<IdentityPasskeyData>();
        builder.Entity<IdentityUserPasskey<Guid>>().Property(p => p.Data)
            .HasConversion(PasskeyDataJson.Converter, PasskeyDataJson.Comparer)
            .HasColumnType("json");
        builder.ApplyConfigurationsFromAssembly(typeof(NestSlateDbContext).Assembly);
    }
}
