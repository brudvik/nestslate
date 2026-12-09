using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NestSlate.Domain.Families;
using NestSlate.Infrastructure.Identity;

namespace NestSlate.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="FamilyMember"/> to <c>FamilyMembers</c>: one row per person and family.</summary>
internal sealed class FamilyMemberConfiguration : IEntityTypeConfiguration<FamilyMember>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<FamilyMember> b)
    {
        b.ToTable("FamilyMembers");
        b.HasKey(x => x.Id);
        // Ids are UUIDv7 set in code; without this EF treats a new child with an id as an existing row.
        b.Property(x => x.Id).ValueGeneratedNever();
        b.HasIndex(x => new { x.FamilyId, x.UserId }).IsUnique();
        b.HasIndex(x => x.UserId);
        b.Property(x => x.Role).IsRequired();
        // Deleting an account removes its memberships.
        b.HasOne<NestSlateUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
