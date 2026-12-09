using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NestSlate.Domain.Families;
using NestSlate.Domain.Invitations;

namespace NestSlate.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="Invitation"/> to <c>Invitations</c>. The token is looked up by its unique hash.</summary>
internal sealed class InvitationConfiguration : IEntityTypeConfiguration<Invitation>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Invitation> b)
    {
        b.ToTable("Invitations");
        b.HasKey(x => x.Id);
        // Ids are UUIDv7 set in code; without this EF treats a new child with an id as an existing row.
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.TokenHash).HasColumnType("binary(32)").IsRequired();
        b.HasIndex(x => x.TokenHash).IsUnique();
        b.Property(x => x.Email).HasMaxLength(256);
        b.HasIndex(x => new { x.FamilyId, x.CreatedAtUtc });
        b.HasIndex(x => new { x.Purpose, x.CreatedAtUtc });
        // Deleting a family removes its invitations.
        b.HasOne<Family>().WithMany().HasForeignKey(x => x.FamilyId).OnDelete(DeleteBehavior.Cascade);
        b.Ignore(x => x.DomainEvents);
    }
}
