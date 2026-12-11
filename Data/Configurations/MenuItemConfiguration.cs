// File: Data/Configurations/MenuItemConfiguration.cs
using Brasa.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Brasa.Data.Configurations;

/// <summary>
/// Fluent configuration for <see cref="MenuItem"/>.
/// </summary>
public class MenuItemConfiguration : BaseEntityConfiguration<MenuItem>
{
    /// <inheritdoc />
    protected override void ConfigureEntity(EntityTypeBuilder<MenuItem> builder)
    {
        builder.ToTable("MenuItems", t =>
        {
            t.HasCheckConstraint("CK_MenuItems_Prices_NonNegative", "[PriceUsd] >= 0 AND [PriceAzn] >= 0");
            t.HasCheckConstraint("CK_MenuItems_PrepMinutes_Positive", "[PrepMinutes] >= 1");
        });

        builder.Property(m => m.Slug)
            .IsRequired()
            .HasMaxLength(60);

        builder.Property(m => m.NameEn)
            .IsRequired()
            .HasMaxLength(120);

        builder.Property(m => m.NameAz)
            .IsRequired()
            .HasMaxLength(120);

        builder.Property(m => m.DescriptionEn)
            .IsRequired()
            .HasMaxLength(600);

        builder.Property(m => m.DescriptionAz)
            .IsRequired()
            .HasMaxLength(600);

        builder.Property(m => m.ImageUnsplashId)
            .IsRequired()
            .HasMaxLength(300);

        builder.Property(m => m.PrepMinutes)
            .IsRequired();

        // Store [Flags] DietTags as int so bitwise flag queries and combinations translate directly in SQL Server.
        builder.Property(m => m.DietTags)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(m => m.PriceUsd)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(m => m.PriceAzn)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(m => m.IsAvailable)
            .IsRequired()
            .HasDefaultValue(true)
            .HasSentinel(true);

        builder.Property(m => m.IsFeatured)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(m => m.SortOrder)
            .IsRequired();

        builder.Property(m => m.ApplicableOptionKind)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(m => m.IsDeleted)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(m => m.DeletedAtUtc)
            .IsRequired(false);

        builder.Property(m => m.NormalizedSearchText)
            .IsRequired()
            .HasMaxLength(2000)
            .HasColumnType("nvarchar(2000)")
            .HasDefaultValue(string.Empty);

        // Global soft-delete filter hides deleted dishes from standard catalog queries.
        builder.HasQueryFilter(m => !m.IsDeleted);

        // Restrict deleting a category while dishes remain assigned so menu structure and history stay consistent.
        builder.HasOne(m => m.Category)
            .WithMany(c => c.Items)
            .HasForeignKey(m => m.CategoryId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        // Filtered unique index allows reusing slugs only after an item is soft-deleted.
        builder.HasIndex(m => m.Slug)
            .IsUnique()
            .HasFilter("[IsDeleted] = 0")
            .HasDatabaseName("IX_MenuItems_Slug_Active");

        builder.HasIndex(m => new { m.CategoryId, m.IsAvailable, m.SortOrder })
            .HasDatabaseName("IX_MenuItems_Category_Available_Sort");
    }
}
