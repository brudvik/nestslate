using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NestSlate.Domain.Families;
using NestSlate.Domain.Lists;

namespace NestSlate.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="FamilyList"/> to <c>FamilyLists</c>, with its items; removed with the family.</summary>
internal sealed class FamilyListConfiguration : IEntityTypeConfiguration<FamilyList>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<FamilyList> b)
    {
        b.ToTable("FamilyLists");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Kind).HasConversion<int>();
        b.Property(x => x.Name).HasMaxLength(FamilyList.MaxNameLength).IsRequired();
        b.HasIndex(x => x.FamilyId);
        b.HasOne<Family>().WithMany().HasForeignKey(x => x.FamilyId).OnDelete(DeleteBehavior.Cascade);
        b.Ignore(x => x.DomainEvents);

        // Items belong to the list: loaded with Include, changed only through the list's methods.
        b.HasMany(x => x.Items).WithOne().HasForeignKey(i => i.ListId).OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.Items).HasField("_items").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

/// <summary>Maps <see cref="ListItem"/> to <c>ListItems</c>.</summary>
internal sealed class ListItemConfiguration : IEntityTypeConfiguration<ListItem>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ListItem> b)
    {
        b.ToTable("ListItems");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Text).HasMaxLength(ListItem.MaxTextLength).IsRequired();
        b.HasIndex(x => x.ListId);
    }
}

/// <summary>Maps <see cref="StarAward"/>: one row per star, counted per member and week.</summary>
internal sealed class StarAwardConfiguration : IEntityTypeConfiguration<StarAward>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<StarAward> b)
    {
        b.ToTable("StarAwards");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.HasIndex(x => new { x.FamilyId, x.AwardedAtUtc });
        b.HasIndex(x => x.ItemId);
        b.HasOne<Family>().WithMany().HasForeignKey(x => x.FamilyId).OnDelete(DeleteBehavior.Cascade);
        b.Ignore(x => x.DomainEvents);
    }
}
