using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NestSlate.Domain.Families;
using NestSlate.Domain.Meals;

namespace NestSlate.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="Meal"/>: one per family and date, removed with the family.</summary>
internal sealed class MealConfiguration : IEntityTypeConfiguration<Meal>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Meal> b)
    {
        b.ToTable("Meals");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        // MySql.EntityFrameworkCore reads a date column as DateTime only; convert at the edge.
        b.Property(x => x.Date).HasColumnType("date").HasConversion(d => d.ToDateTime(TimeOnly.MinValue), d => DateOnly.FromDateTime(d));
        b.Property(x => x.Text).HasMaxLength(Meal.MaxTextLength).IsRequired();
        b.HasIndex(x => new { x.FamilyId, x.Date }).IsUnique();
        b.HasOne<Family>().WithMany().HasForeignKey(x => x.FamilyId).OnDelete(DeleteBehavior.Cascade);
        b.Ignore(x => x.DomainEvents);
    }
}
