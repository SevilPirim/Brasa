// File: Data/Configurations/CartItemConfiguration.cs
using Brasa.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Brasa.Data.Configurations;

/// <summary>
/// Fluent configuration for <see cref="CartItem"/>.
/// </summary>
public class CartItemConfiguration : IEntityTypeConfiguration<CartItem>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<CartItem> builder)
    {
        builder.ToTable("CartItems", t =>
        {
            t.HasCheckConstraint("CK_CartItems_Quantity_Range", "[Quantity] BETWEEN 1 AND 20");
            t.HasCheckConstraint(
                "CK_CartItems_Kind_Valid",
                "([IsGiftCard] = 1 AND [MenuItemId] IS NULL AND [GiftCardAmountUsd] > 0 AND [GiftCardAmountAzn] > 0) OR ([IsGiftCard] = 0 AND [MenuItemId] IS NOT NULL)");
        });

        builder.Property(ci => ci.GiftCardAmountUsd)
            .HasPrecision(18, 2);

        builder.Property(ci => ci.GiftCardAmountAzn)
            .HasPrecision(18, 2);

        builder.Property(ci => ci.Quantity)
            .IsRequired()
            .HasDefaultValue(1);

        builder.Property(ci => ci.Note)
            .HasMaxLength(300);

        builder.HasOne(ci => ci.Cart)
            .WithMany(c => c.Items)
            .HasForeignKey(ci => ci.CartId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(ci => ci.MenuItem)
            .WithMany()
            .HasForeignKey(ci => ci.MenuItemId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        // NoAction breaks SQL Server multiple cascade paths between MenuItemOption FKs.
        builder.HasOne(ci => ci.DonenessOption)
            .WithMany()
            .HasForeignKey(ci => ci.DonenessOptionId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(ci => ci.SideOption)
            .WithMany()
            .HasForeignKey(ci => ci.SideOptionId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(ci => ci.CartId)
            .HasDatabaseName("IX_CartItems_CartId");
    }
}
