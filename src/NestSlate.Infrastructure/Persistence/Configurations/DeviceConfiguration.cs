using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NestSlate.Domain.Dashboards;
using NestSlate.Domain.Devices;
using NestSlate.Domain.Families;

namespace NestSlate.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="Device"/> to the <c>Devices</c> table.</summary>
internal sealed class DeviceConfiguration : IEntityTypeConfiguration<Device>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Device> b)
    {
        b.ToTable("Devices", t => t.HasCheckConstraint("CK_Devices_Revoked",
            "(`RevokedAtUtc` IS NULL AND `RevokedBy` IS NULL) OR (`RevokedAtUtc` IS NOT NULL AND `RevokedBy` IS NOT NULL)"));
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Name).HasMaxLength(Device.MaxNameLength).IsRequired();
        b.Property(x => x.Locale).HasMaxLength(5);
        b.Property(x => x.TimeZone).HasMaxLength(64);
        b.Property(x => x.Night).HasConversion<int>();
        b.Property(x => x.Rotation).HasColumnType("json").HasConversion(WidgetsJson.RotationConverter, WidgetsJson.RotationComparer).IsRequired();
        b.Property(x => x.RotationSeconds).HasDefaultValue(Device.DefaultRotationSeconds);
        b.Property(x => x.TokenHash).HasColumnType("binary(32)").IsRequired();
        b.HasIndex(x => x.TokenHash).IsUnique();
        b.Property(x => x.PendingTokenHash).HasColumnType("binary(32)");
        b.HasIndex(x => x.PendingTokenHash).IsUnique();
        b.HasIndex(x => new { x.FamilyId, x.RevokedAtUtc });
        b.HasOne<Family>().WithMany().HasForeignKey(x => x.FamilyId).OnDelete(DeleteBehavior.Cascade);
        // Deleting a board leaves its displays connected, showing no board.
        b.HasOne<Dashboard>().WithMany().HasForeignKey(x => x.DashboardId).OnDelete(DeleteBehavior.SetNull);
        b.Ignore(x => x.DomainEvents);
        b.Ignore(x => x.IsActive);
    }
}
