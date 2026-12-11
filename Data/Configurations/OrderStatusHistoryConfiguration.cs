// File: Data/Configurations/OrderStatusHistoryConfiguration.cs
using Brasa.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Brasa.Data.Configurations;

/// <summary>
/// Fluent configuration for <see cref="OrderStatusHistory"/>.
/// </summary>
public class OrderStatusHistoryConfiguration : BaseEntityConfiguration<OrderStatusHistory>
{
    /// <inheritdoc />
    protected override void ConfigureEntity(EntityTypeBuilder<OrderStatusHistory> builder)
    {
        builder.ToTable("OrderStatusHistories");

        builder.Property(h => h.Status)
            .HasConversion<string>()
            .HasMaxLength(24)
            .IsRequired();

        builder.Property(h => h.ChangedAtUtc)
            .IsRequired();

        builder.Property(h => h.ChangedBy)
            .HasMaxLength(100);

        builder.Property(h => h.NoteEn)
            .HasMaxLength(300);

        builder.Property(h => h.NoteAz)
            .HasMaxLength(300);

        // Cascade when parent order is purged because status history has no meaning outside its order.
        builder.HasOne(h => h.Order)
            .WithMany(o => o.StatusHistory)
            .HasForeignKey(h => h.OrderId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(h => new { h.OrderId, h.ChangedAtUtc })
            .HasDatabaseName("IX_OrderStatusHistories_OrderId_ChangedAtUtc");
    }
}
