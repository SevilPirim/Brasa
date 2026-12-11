// File: Data/Configurations/OrderItemConfiguration.cs
using Brasa.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Brasa.Data.Configurations;

/// <summary>
/// Fluent configuration for <see cref="OrderItem"/>.
/// </summary>
public class OrderItemConfiguration : BaseEntityConfiguration<OrderItem>
{
    /// <inheritdoc />
    protected override void ConfigureEntity(EntityTypeBuilder<OrderItem> builder)
    {
        builder.ToTable("OrderItems", t =>
        {
            t.HasCheckConstraint(
                "CK_OrderItems_Amounts_NonNegative",
                "[UnitPriceUsd] >= 0 AND [UnitPriceAzn] >= 0 AND [OptionsUnitPriceUsd] >= 0 AND [OptionsUnitPriceAzn] >= 0 AND [LineTotalUsd] >= 0 AND [LineTotalAzn] >= 0");
            t.HasCheckConstraint("CK_OrderItems_Quantity_Positive", "[Quantity] >= 1");
        });

        builder.Property(i => i.MenuItemId)
            .IsRequired(false);

        builder.Property(i => i.IsGiftCard)
            .IsRequired();

        builder.Property(i => i.ItemNameEn)
            .IsRequired()
            .HasMaxLength(140);

        builder.Property(i => i.ItemNameAz)
            .IsRequired()
            .HasMaxLength(140);

        builder.Property(i => i.Quantity)
            .IsRequired();

        builder.Property(i => i.UnitPriceUsd)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(i => i.UnitPriceAzn)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(i => i.OptionsUnitPriceUsd)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(i => i.OptionsUnitPriceAzn)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(i => i.LineTotalUsd)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(i => i.LineTotalAzn)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(i => i.SpecialInstructions)
            .HasMaxLength(300);

        // Cascade from Order so line items are owned strictly by their parent order.
        builder.HasOne(i => i.Order)
            .WithMany(o => o.Items)
            .HasForeignKey(i => i.OrderId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        // SetNull on MenuItem preserves immutable purchase-time snapshots even if a catalog dish is later purged.
        builder.HasOne(i => i.MenuItem)
            .WithMany(m => m.OrderItems)
            .HasForeignKey(i => i.MenuItemId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(i => i.OrderId)
            .HasDatabaseName("IX_OrderItems_OrderId");
    }
}
