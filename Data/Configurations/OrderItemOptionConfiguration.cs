// File: Data/Configurations/OrderItemOptionConfiguration.cs
using Brasa.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Brasa.Data.Configurations;

/// <summary>
/// Fluent configuration for <see cref="OrderItemOption"/>.
/// </summary>
public class OrderItemOptionConfiguration : BaseEntityConfiguration<OrderItemOption>
{
    /// <inheritdoc />
    protected override void ConfigureEntity(EntityTypeBuilder<OrderItemOption> builder)
    {
        builder.ToTable("OrderItemOptions", t =>
        {
            t.HasCheckConstraint("CK_OrderItemOptions_Prices_NonNegative", "[ExtraPriceUsd] >= 0 AND [ExtraPriceAzn] >= 0");
        });

        builder.Property(o => o.MenuItemOptionId)
            .IsRequired(false);

        builder.Property(o => o.OptionType)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(o => o.OptionNameEn)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(o => o.OptionNameAz)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(o => o.ExtraPriceUsd)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(o => o.ExtraPriceAzn)
            .HasPrecision(18, 2)
            .IsRequired();

        // Cascade from OrderItem because option snapshots belong exclusively to their parent order line.
        builder.HasOne(o => o.OrderItem)
            .WithMany(i => i.Options)
            .HasForeignKey(o => o.OrderItemId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        // SetNull preserves historical option snapshots if the catalog option is deleted.
        builder.HasOne(o => o.MenuItemOption)
            .WithMany()
            .HasForeignKey(o => o.MenuItemOptionId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(o => o.OrderItemId)
            .HasDatabaseName("IX_OrderItemOptions_OrderItemId");
    }
}
