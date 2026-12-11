// File: Data/Configurations/RestaurantTableConfiguration.cs
using Brasa.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Brasa.Data.Configurations;

/// <summary>
/// Fluent configuration for <see cref="RestaurantTable"/>.
/// </summary>
public class RestaurantTableConfiguration : BaseEntityConfiguration<RestaurantTable>
{
    /// <inheritdoc />
    protected override void ConfigureEntity(EntityTypeBuilder<RestaurantTable> builder)
    {
        builder.ToTable("RestaurantTables", t =>
        {
            t.HasCheckConstraint("CK_RestaurantTables_Capacity_Range", "[Capacity] BETWEEN 1 AND 20");
        });

        builder.Property(t => t.Code)
            .IsRequired()
            .HasMaxLength(16);

        builder.Property(t => t.NameEn)
            .IsRequired()
            .HasMaxLength(80);

        builder.Property(t => t.NameAz)
            .IsRequired()
            .HasMaxLength(80);

        builder.Property(t => t.Area)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(t => t.Capacity)
            .IsRequired();

        builder.Property(t => t.FloorPlanX)
            .IsRequired();

        builder.Property(t => t.FloorPlanY)
            .IsRequired();

        builder.Property(t => t.FloorPlanWidth)
            .IsRequired();

        builder.Property(t => t.FloorPlanHeight)
            .IsRequired();

        builder.Property(t => t.Shape)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(t => t.IsActive)
            .IsRequired()
            .HasDefaultValue(true)
            .HasSentinel(true);

        builder.Property(t => t.SortOrder)
            .IsRequired();

        builder.HasIndex(t => t.Code)
            .IsUnique()
            .HasDatabaseName("IX_RestaurantTables_Code");

        builder.HasIndex(t => new { t.Area, t.IsActive, t.SortOrder })
            .HasDatabaseName("IX_RestaurantTables_Area_IsActive_Sort");
    }
}
