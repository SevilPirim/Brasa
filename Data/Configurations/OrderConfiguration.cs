// File: Data/Configurations/OrderConfiguration.cs
using Brasa.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Brasa.Data.Configurations;

/// <summary>
/// Fluent configuration for <see cref="Order"/>.
/// </summary>
public class OrderConfiguration : BaseEntityConfiguration<Order>
{
    /// <inheritdoc />
    protected override void ConfigureEntity(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("Orders", t =>
        {
            t.HasCheckConstraint(
                "CK_Orders_Amounts_NonNegative",
                "[SubtotalUsd] >= 0 AND [SubtotalAzn] >= 0 AND [DeliveryFeeUsd] >= 0 AND [DeliveryFeeAzn] >= 0 AND [TipUsd] >= 0 AND [TipAzn] >= 0 AND [TotalUsd] >= 0 AND [TotalAzn] >= 0");
            t.HasCheckConstraint("CK_Orders_TipPercent_Allowed", "[TipPercent] IN (0, 10, 15)");
        });

        builder.Property(o => o.OrderNumber)
            .IsRequired()
            .HasMaxLength(16);

        builder.Property(o => o.OrderType)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(o => o.Status)
            .HasConversion<string>()
            .HasMaxLength(24)
            .IsRequired();

        builder.Property(o => o.Language)
            .HasConversion<string>()
            .HasMaxLength(8)
            .IsRequired();

        builder.Property(o => o.CustomerName)
            .IsRequired()
            .HasMaxLength(120);

        builder.Property(o => o.CustomerPhone)
            .IsRequired()
            .HasMaxLength(40);

        builder.Property(o => o.CustomerEmail)
            .HasMaxLength(160);

        builder.Property(o => o.DeliveryAddress)
            .HasMaxLength(300);

        builder.Property(o => o.DeliveryNotes)
            .HasMaxLength(500);

        builder.Property(o => o.TipPercent)
            .IsRequired();

        builder.Property(o => o.SubtotalUsd)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(o => o.SubtotalAzn)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(o => o.DeliveryFeeUsd)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(o => o.DeliveryFeeAzn)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(o => o.TipUsd)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(o => o.TipAzn)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(o => o.TotalUsd)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(o => o.TotalAzn)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(o => o.EstimatedMinutes)
            .IsRequired();

        builder.Property(o => o.CancelReason)
            .HasMaxLength(400);

        builder.Property(o => o.CustomerUserId)
            .IsRequired(false);

        builder.HasOne(o => o.CustomerUser)
            .WithMany(u => u.Orders)
            .HasForeignKey(o => o.CustomerUserId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(o => o.OrderNumber)
            .IsUnique()
            .HasDatabaseName("IX_Orders_OrderNumber");

        builder.HasIndex(o => o.CustomerUserId)
            .HasDatabaseName("IX_Orders_CustomerUserId");

        builder.HasIndex(o => new { o.Status, o.CreatedAtUtc })
            .HasDatabaseName("IX_Orders_Status_CreatedAtUtc");
    }
}
