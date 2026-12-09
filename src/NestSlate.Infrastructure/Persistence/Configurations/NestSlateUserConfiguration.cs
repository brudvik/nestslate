using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NestSlate.Infrastructure.Identity;

namespace NestSlate.Infrastructure.Persistence.Configurations;

/// <summary>Maps NestSlate's own columns on Identity's <c>AspNetUsers</c> table.</summary>
internal sealed class NestSlateUserConfiguration : IEntityTypeConfiguration<NestSlateUser>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<NestSlateUser> b)
    {
        b.Property(x => x.DisplayName).HasMaxLength(120).IsRequired();
        b.Property(x => x.Locale).HasMaxLength(10).IsRequired();
        b.Property(x => x.SignInCodeHash).HasColumnType("binary(32)");
    }
}
