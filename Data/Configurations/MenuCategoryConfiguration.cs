// File: Data/Configurations/MenuCategoryConfiguration.cs
using Brasa.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Brasa.Data.Configurations;

/// <summary>
/// Fluent configuration for <see cref="MenuCategory"/>.
/// </summary>
public class MenuCategoryConfiguration : BaseEntityConfiguration<MenuCategory>
{
    /// <inheritdoc />
    protected override void ConfigureEntity(EntityTypeBuilder<MenuCategory> builder)
    {
        builder.ToTable("MenuCategories", t =>
        {
            t.HasCheckConstraint("CK_MenuCategories_SortOrder_NonNegative", "[SortOrder] >= 0");
        });

        builder.Property(c => c.Slug)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(c => c.NameEn)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(c => c.NameAz)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(c => c.DescriptionEn)
            .HasMaxLength(400);

        builder.Property(c => c.DescriptionAz)
            .HasMaxLength(400);

        builder.Property(c => c.SortOrder)
            .IsRequired();

        builder.Property(c => c.IconKey)
            .IsRequired()
            .HasMaxLength(40);

        builder.Property(c => c.IsActive)
            .IsRequired()
            .HasDefaultValue(true)
            .HasSentinel(true);

        builder.HasIndex(c => c.Slug)
            .IsUnique()
            .HasDatabaseName("IX_MenuCategories_Slug");

        builder.HasIndex(c => new { c.IsActive, c.SortOrder })
            .HasDatabaseName("IX_MenuCategories_IsActive_SortOrder");
    }
}
