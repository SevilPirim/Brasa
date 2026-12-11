// File: Data/Configurations/MenuItemOptionLinkConfiguration.cs
using Brasa.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Brasa.Data.Configurations;

/// <summary>
/// Fluent configuration for <see cref="MenuItemOptionLink"/>.
/// </summary>
public class MenuItemOptionLinkConfiguration : BaseEntityConfiguration<MenuItemOptionLink>
{
    /// <inheritdoc />
    protected override void ConfigureEntity(EntityTypeBuilder<MenuItemOptionLink> builder)
    {
        builder.ToTable("MenuItemOptionLinks");

        builder.Property(l => l.SortOrder)
            .IsRequired();

        builder.Property(l => l.IsDefault)
            .IsRequired()
            .HasDefaultValue(false);

        builder.HasIndex(l => new { l.MenuItemId, l.MenuItemOptionId })
            .IsUnique()
            .HasDatabaseName("IX_MenuItemOptionLinks_Item_Option");

        // Mirror MenuItem soft-delete query filter to prevent required-navigation query filter warnings.
        builder.HasQueryFilter(l => l.MenuItem != null && !l.MenuItem.IsDeleted);

        // Cascade when a dish is permanently removed because link rows have no standalone meaning.
        builder.HasOne(l => l.MenuItem)
            .WithMany(m => m.OptionLinks)
            .HasForeignKey(l => l.MenuItemId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        // Restrict deleting an option while dishes still reference it; avoids accidental unlinking and multiple cascade paths.
        builder.HasOne(l => l.MenuItemOption)
            .WithMany(o => o.ItemLinks)
            .HasForeignKey(l => l.MenuItemOptionId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);
    }
}
