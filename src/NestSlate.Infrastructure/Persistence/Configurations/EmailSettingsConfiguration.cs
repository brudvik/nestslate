using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NestSlate.Domain.Platform;

namespace NestSlate.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="EmailSettings"/> to the <c>EmailSettings</c> table (at most one row).</summary>
internal sealed class EmailSettingsConfiguration : IEntityTypeConfiguration<EmailSettings>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<EmailSettings> b)
    {
        b.ToTable("EmailSettings");
        b.HasKey(x => x.Id);
        b.Property(x => x.Host).HasMaxLength(255).IsRequired();
        b.Property(x => x.Security).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.UserName).HasMaxLength(255).IsRequired();
        b.Property(x => x.PasswordProtected).HasMaxLength(2000);
        b.Property(x => x.FromAddress).HasMaxLength(255).IsRequired();
        b.Property(x => x.FromName).HasMaxLength(120).IsRequired();
        b.Ignore(x => x.DomainEvents);
    }
}
