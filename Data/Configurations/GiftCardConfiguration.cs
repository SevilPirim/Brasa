// File: Data/Configurations/GiftCardConfiguration.cs
using Brasa.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Brasa.Data.Configurations;

/// <summary>
/// Fluent configuration for <see cref="GiftCard"/>.
/// </summary>
public class GiftCardConfiguration : BaseEntityConfiguration<GiftCard>
{
    /// <inheritdoc />
    protected override void ConfigureEntity(EntityTypeBuilder<GiftCard> builder)
    {
        builder.ToTable("GiftCards", t =>
        {
            t.HasCheckConstraint(
                "CK_GiftCards_Amounts_NonNegative",
                "[InitialAmountUsd] >= 0 AND [InitialAmountAzn] >= 0 AND [RemainingBalanceUsd] >= 0 AND [RemainingBalanceAzn] >= 0");
        });

        builder.Property(g => g.Code)
            .IsRequired()
            .HasMaxLength(16);

        builder.Property(g => g.OrderId)
            .IsRequired(false);

        builder.Property(g => g.OrderItemId)
            .IsRequired(false);

        builder.Property(g => g.InitialAmountUsd)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(g => g.InitialAmountAzn)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(g => g.RemainingBalanceUsd)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(g => g.RemainingBalanceAzn)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(g => g.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(g => g.RecipientName)
            .HasMaxLength(120);

        builder.Property(g => g.RecipientEmail)
            .HasMaxLength(160);

        builder.Property(g => g.SenderName)
            .HasMaxLength(120);

        builder.Property(g => g.PersonalMessage)
            .HasMaxLength(400);

        // Restrict deletes on both Order and OrderItem to safeguard redeemable balances and prevent SQL Server multiple cascade paths.
        builder.HasOne(g => g.Order)
            .WithMany(o => o.GiftCards)
            .HasForeignKey(g => g.OrderId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(g => g.OrderItem)
            .WithOne(i => i.GiftCard)
            .HasForeignKey<GiftCard>(g => g.OrderItemId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(g => g.Code)
            .IsUnique()
            .HasDatabaseName("IX_GiftCards_Code");

        builder.HasIndex(g => g.OrderItemId)
            .IsUnique()
            .HasFilter("[OrderItemId] IS NOT NULL")
            .HasDatabaseName("IX_GiftCards_OrderItemId");
    }
}
