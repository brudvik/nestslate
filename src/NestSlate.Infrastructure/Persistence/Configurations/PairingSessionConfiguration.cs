using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NestSlate.Domain.Pairing;

namespace NestSlate.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="PairingSession"/> to the <c>PairingSessions</c> table.</summary>
internal sealed class PairingSessionConfiguration : IEntityTypeConfiguration<PairingSession>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<PairingSession> b)
    {
        b.ToTable("PairingSessions");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.CodeHash).HasColumnType("binary(32)").IsRequired();
        b.Property(x => x.TokenHash).HasColumnType("binary(32)").IsRequired();
        b.Property(x => x.DeviceInfo).HasMaxLength(200).IsRequired();
        b.HasIndex(x => x.CodeHash).IsUnique();
        b.HasIndex(x => x.TokenHash).IsUnique();
        b.HasIndex(x => x.ExpiresAtUtc);
        b.Ignore(x => x.DomainEvents);
    }
}
