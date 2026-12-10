using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NestSlate.Domain.Dashboards;
using NestSlate.Domain.Families;

namespace NestSlate.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="Dashboard"/> to the <c>Dashboards</c> table, with the widgets as a JSON column.</summary>
internal sealed class DashboardConfiguration : IEntityTypeConfiguration<Dashboard>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Dashboard> b)
    {
        b.ToTable("Dashboards");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Name).HasMaxLength(Dashboard.MaxNameLength).IsRequired();
        b.Ignore(x => x.Widgets);
        b.Property<List<WidgetPlacement>>("_widgets").HasColumnName("Widgets").HasColumnType("json")
            .HasConversion(WidgetsJson.Converter, WidgetsJson.Comparer).IsRequired();
        b.Ignore(x => x.Layouts);
        b.Property<List<BoardLayout>>("_layouts").HasColumnName("Layouts").HasColumnType("json")
            .HasConversion(WidgetsJson.LayoutsConverter, WidgetsJson.LayoutsComparer).IsRequired();
        b.HasIndex(x => x.FamilyId);
        b.HasOne<Family>().WithMany().HasForeignKey(x => x.FamilyId).OnDelete(DeleteBehavior.Cascade);
        b.Ignore(x => x.DomainEvents);
    }
}
