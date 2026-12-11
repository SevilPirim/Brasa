// File: Data/Configurations/CartConfiguration.cs
using Brasa.Domain.Entities;
using Brasa.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Brasa.Data.Configurations;

/// <summary>
/// Fluent configuration for <see cref="Cart"/>.
/// </summary>
public class CartConfiguration : IEntityTypeConfiguration<Cart>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Cart> builder)
    {
        builder.ToTable("Carts", t =>
        {
            t.HasCheckConstraint("CK_Carts_TipPercent_Allowed", "[TipPercent] IN (0, 10, 15)");
        });

        builder.Property(c => c.CustomerUserId)
            .IsRequired(false);

        builder.Property(c => c.AnonymousToken)
            .IsRequired(false);

        builder.Property(c => c.Language)
            .HasConversion<string>()
            .HasMaxLength(8)
            .IsRequired()
            .HasDefaultValue(Language.En);

        builder.Property(c => c.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired()
            .HasDefaultValue(CartStatus.Active);

        builder.Property(c => c.OrderType)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired()
            .HasDefaultValue(OrderType.Delivery);

        builder.Property(c => c.TipPercent)
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(c => c.UpdatedAtUtc)
            .HasColumnType("datetime2(3)")
            .IsRequired();

        // Deleting an ApplicationUser cascades cleanup of that user's carts and line items.
        builder.HasOne(c => c.CustomerUser)
            .WithMany(u => u.Carts)
            .HasForeignKey(c => c.CustomerUserId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(c => new { c.CustomerUserId, c.Status })
            .HasDatabaseName("IX_Carts_CustomerUserId_Status");

        builder.HasIndex(c => c.AnonymousToken)
            .HasDatabaseName("IX_Carts_AnonymousToken");

        // Guarantee at most one active cart per authenticated customer and per anonymous token.
        builder.HasIndex(c => c.CustomerUserId)
            .IsUnique()
            .HasFilter("[CustomerUserId] IS NOT NULL AND [Status] = N'Active'")
            .HasDatabaseName("IX_Carts_Active_CustomerUserId");

        builder.HasIndex(c => c.AnonymousToken)
            .IsUnique()
            .HasFilter("[AnonymousToken] IS NOT NULL AND [Status] = N'Active'")
            .HasDatabaseName("IX_Carts_Active_AnonymousToken");
    }
}
