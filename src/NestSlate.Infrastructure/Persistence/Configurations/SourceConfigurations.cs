using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NestSlate.Domain.Families;
using NestSlate.Domain.Platform;
using NestSlate.Domain.Sources;

namespace NestSlate.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="SourceSettings"/> to <c>SourceSettings</c> (one row).</summary>
internal sealed class SourceSettingsConfiguration : IEntityTypeConfiguration<SourceSettings>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<SourceSettings> b)
    {
        b.ToTable("SourceSettings");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.MetContact).HasMaxLength(SourceSettings.MaxContactLength);
        b.Property(x => x.EnturClientName).HasMaxLength(SourceSettings.MaxClientNameLength);
        b.Property(x => x.SupportThresholdNok).HasPrecision(8, 4).HasDefaultValue(SourceSettings.DefaultSupportThresholdNok);
        b.Property(x => x.SupportPercent).HasDefaultValue(SourceSettings.DefaultSupportPercent);
        b.Property(x => x.NorgesprisNok).HasPrecision(8, 4).HasDefaultValue(SourceSettings.DefaultNorgesprisNok);
        b.Property(x => x.WasteKeyProtected).HasColumnType("text");
        b.Ignore(x => x.DomainEvents);
    }
}

/// <summary>Maps <see cref="FamilySource"/> to <c>FamilySources</c>; the link is stored encrypted.</summary>
internal sealed class FamilySourceConfiguration : IEntityTypeConfiguration<FamilySource>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<FamilySource> b)
    {
        b.ToTable("FamilySources");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Name).HasMaxLength(FamilySource.MaxNameLength).IsRequired();
        b.Property(x => x.UrlProtected).HasColumnType("text").IsRequired();
        b.Property(x => x.Host).HasMaxLength(200).IsRequired();
        b.HasIndex(x => x.FamilyId);
        b.HasOne<Family>().WithMany().HasForeignKey(x => x.FamilyId).OnDelete(DeleteBehavior.Cascade);
        b.Ignore(x => x.SnapshotKey);
        b.Ignore(x => x.DomainEvents);
    }
}

/// <summary>Maps <see cref="SourceSnapshot"/> to <c>SourceSnapshots</c>, keyed by its text key.</summary>
internal sealed class SourceSnapshotConfiguration : IEntityTypeConfiguration<SourceSnapshot>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<SourceSnapshot> b)
    {
        b.ToTable("SourceSnapshots");
        b.HasKey(x => x.Key);
        b.Property(x => x.Key).HasMaxLength(120);
        b.Property(x => x.Data).HasColumnType("json");
        b.Property(x => x.Error).HasMaxLength(60);
        b.HasIndex(x => x.NextFetchAtUtc);
    }
}
