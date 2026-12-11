// File: Data/Configurations/CartItemOptionConfiguration.cs
using Brasa.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Brasa.Data.Configurations;

/// <summary>
/// Fluent configuration for <see cref="CartItemOption"/>.
/// </summary>
public class CartItemOptionConfiguration : IEntityTypeConfiguration<CartItemOption>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<CartItemOption> builder)
    {
        builder.ToTable("CartItemOptions");

        builder.HasOne(cio => cio.CartItem)
            .WithMany(ci => ci.AddOnOptions)
            .HasForeignKey(cio => cio.CartItemId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(cio => cio.MenuItemOption)
            .WithMany()
            .HasForeignKey(cio => cio.MenuItemOptionId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(cio => new { cio.CartItemId, cio.MenuItemOptionId })
            .IsUnique()
            .HasDatabaseName("IX_CartItemOptions_CartItemId_MenuItemOptionId");
    }
}
