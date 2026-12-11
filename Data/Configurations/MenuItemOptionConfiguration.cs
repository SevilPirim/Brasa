// File: Data/Configurations/MenuItemOptionConfiguration.cs
using Brasa.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Brasa.Data.Configurations;

/// <summary>
/// Fluent configuration for <see cref="MenuItemOption"/>.
/// </summary>
public class MenuItemOptionConfiguration : BaseEntityConfiguration<MenuItemOption>
{
    /// <inheritdoc />
    protected override void ConfigureEntity(EntityTypeBuilder<MenuItemOption> builder)
    {
        builder.ToTable("MenuItemOptions", t =>
        {
            t.HasCheckConstraint("CK_MenuItemOptions_ExtraPrices_NonNegative", "[ExtraPriceUsd] >= 0 AND [ExtraPriceAzn] >= 0");
        });

        builder.Property(o => o.Code)
            .IsRequired()
            .HasMaxLength(60);

        builder.Property(o => o.NameEn)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(o => o.NameAz)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(o => o.OptionType)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(o => o.Applicability)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(o => o.ExtraPriceUsd)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(o => o.ExtraPriceAzn)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(o => o.IsRequired)
            .IsRequired();

        builder.Property(o => o.IsAvailable)
            .IsRequired()
            .HasDefaultValue(true)
            .HasSentinel(true);

        builder.Property(o => o.SortOrder)
            .IsRequired();

        builder.HasIndex(o => o.Code)
            .IsUnique()
            .HasDatabaseName("IX_MenuItemOptions_Code");

        builder.HasIndex(o => new { o.OptionType, o.Applicability, o.SortOrder })
            .HasDatabaseName("IX_MenuItemOptions_Type_Applicability_Sort");
    }
}
