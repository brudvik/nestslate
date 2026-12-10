using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NestSlate.Domain.Families;
using NestSlate.Domain.SmartHome;

namespace NestSlate.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="SmartHomeConnection"/>: one per family and system, removed with the family.</summary>
internal sealed class SmartHomeConfiguration : IEntityTypeConfiguration<SmartHomeConnection>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<SmartHomeConnection> b)
    {
        b.ToTable("SmartHomeConnections");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Provider).HasConversion<int>();
        b.Property(x => x.BaseUrl).HasMaxLength(SmartHomeConnection.MaxUrlLength).IsRequired();
        b.Property(x => x.TokenProtected).HasMaxLength(4000).IsRequired();
        b.HasIndex(x => new { x.FamilyId, x.Provider }).IsUnique();
        b.HasOne<Family>().WithMany().HasForeignKey(x => x.FamilyId).OnDelete(DeleteBehavior.Cascade);
        b.Ignore(x => x.DomainEvents);
    }
}
