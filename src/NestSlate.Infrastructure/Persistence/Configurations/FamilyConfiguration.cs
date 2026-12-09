using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NestSlate.Domain.Families;

namespace NestSlate.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="Family"/> to the <c>Families</c> table.</summary>
internal sealed class FamilyConfiguration : IEntityTypeConfiguration<Family>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Family> b)
    {
        b.ToTable("Families");
        b.HasKey(x => x.Id);
        b.Property(x => x.Name).HasMaxLength(120).IsRequired();
        b.Property(x => x.TimeZone).HasMaxLength(64).IsRequired();
        b.Property(x => x.Locale).HasMaxLength(10).IsRequired();
        b.HasIndex(x => x.OwnerId);
        b.Ignore(x => x.DomainEvents);
    }
}
