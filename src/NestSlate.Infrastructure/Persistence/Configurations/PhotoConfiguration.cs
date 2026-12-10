using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NestSlate.Domain.Families;
using NestSlate.Domain.Photos;

namespace NestSlate.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="FamilyPhoto"/> to <c>FamilyPhotos</c>; the pictures themselves lie on disk.</summary>
internal sealed class PhotoConfiguration : IEntityTypeConfiguration<FamilyPhoto>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<FamilyPhoto> b)
    {
        b.ToTable("FamilyPhotos");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.HasIndex(x => new { x.FamilyId, x.UploadedAtUtc });
        b.HasOne<Family>().WithMany().HasForeignKey(x => x.FamilyId).OnDelete(DeleteBehavior.Cascade);
        b.Ignore(x => x.DomainEvents);
    }
}
