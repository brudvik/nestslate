using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NestSlate.Domain.Families;
using NestSlate.Domain.Messages;
using NestSlate.Domain.Occasions;

namespace NestSlate.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="FamilyMessage"/> to <c>FamilyMessages</c>; removed with the family.</summary>
internal sealed class FamilyMessageConfiguration : IEntityTypeConfiguration<FamilyMessage>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<FamilyMessage> b)
    {
        b.ToTable("FamilyMessages");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Text).HasMaxLength(FamilyMessage.MaxTextLength).IsRequired();
        b.Property(x => x.Via).HasMaxLength(MessageHook.MaxNameLength);
        b.HasIndex(x => new { x.FamilyId, x.PostedAtUtc });
        b.HasOne<Family>().WithMany().HasForeignKey(x => x.FamilyId).OnDelete(DeleteBehavior.Cascade);
        b.Ignore(x => x.DomainEvents);
    }
}

/// <summary>Maps <see cref="Occasion"/> to <c>Occasions</c>; removed with the family.</summary>
internal sealed class OccasionConfiguration : IEntityTypeConfiguration<Occasion>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Occasion> b)
    {
        b.ToTable("Occasions");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Kind).HasConversion<int>();
        b.Property(x => x.Name).HasMaxLength(Occasion.MaxNameLength).IsRequired();
        b.HasIndex(x => x.FamilyId);
        b.HasOne<Family>().WithMany().HasForeignKey(x => x.FamilyId).OnDelete(DeleteBehavior.Cascade);
        b.Ignore(x => x.DomainEvents);
    }
}
