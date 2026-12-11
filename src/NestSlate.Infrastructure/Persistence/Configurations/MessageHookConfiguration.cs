using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NestSlate.Domain.Families;
using NestSlate.Domain.Messages;

namespace NestSlate.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="MessageHook"/>: found by token hash, removed with the family.</summary>
internal sealed class MessageHookConfiguration : IEntityTypeConfiguration<MessageHook>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<MessageHook> b)
    {
        b.ToTable("MessageHooks");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Name).HasMaxLength(MessageHook.MaxNameLength).IsRequired();
        b.Property(x => x.TokenHash).HasColumnType("binary(32)").IsRequired();
        b.HasIndex(x => x.TokenHash).IsUnique();
        b.HasIndex(x => x.FamilyId);
        b.HasOne<Family>().WithMany().HasForeignKey(x => x.FamilyId).OnDelete(DeleteBehavior.Cascade);
        b.Ignore(x => x.DomainEvents);
    }
}
