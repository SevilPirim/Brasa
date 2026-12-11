// File: Domain/Entities/GiftCard.cs
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Brasa.Domain.Enums;

namespace Brasa.Domain.Entities;

/// <summary>
/// Digital gift card issued when purchased as an order line ("GC-XXXX-XXXX").
/// </summary>
public class GiftCard : BaseEntity
{
    /// <summary>Unique formatted gift card code ("GC-XXXX-XXXX").</summary>
    [Required(ErrorMessage = "Gift card code is required.")]
    [MaxLength(16, ErrorMessage = "Gift card code cannot exceed 16 characters.")]
    public string Code { get; set; } = string.Empty;

    /// <summary>Optional foreign key to the order in which this card was purchased.</summary>
    public int? OrderId { get; set; }

    /// <summary>Optional foreign key to the specific order item line that generated this card.</summary>
    public int? OrderItemId { get; set; }

    /// <summary>Face value in USD.</summary>
    [Range(typeof(decimal), "1.00", "5000.00", ErrorMessage = "USD initial amount must be between 1.00 and 5000.00.")]
    [Column(TypeName = "decimal(18,2)")]
    public decimal InitialAmountUsd { get; set; }

    /// <summary>Face value in AZN.</summary>
    [Range(typeof(decimal), "1.00", "10000.00", ErrorMessage = "AZN initial amount must be between 1.00 and 10000.00.")]
    [Column(TypeName = "decimal(18,2)")]
    public decimal InitialAmountAzn { get; set; }

    /// <summary>Remaining redeemable balance in USD.</summary>
    [Range(typeof(decimal), "0.00", "5000.00", ErrorMessage = "USD remaining balance cannot be negative.")]
    [Column(TypeName = "decimal(18,2)")]
    public decimal RemainingBalanceUsd { get; set; }

    /// <summary>Remaining redeemable balance in AZN.</summary>
    [Range(typeof(decimal), "0.00", "10000.00", ErrorMessage = "AZN remaining balance cannot be negative.")]
    [Column(TypeName = "decimal(18,2)")]
    public decimal RemainingBalanceAzn { get; set; }

    /// <summary>Current redemption lifecycle state.</summary>
    public GiftCardStatus Status { get; set; } = GiftCardStatus.Active;

    /// <summary>Optional gift recipient name.</summary>
    [MaxLength(120, ErrorMessage = "Recipient name cannot exceed 120 characters.")]
    public string? RecipientName { get; set; }

    /// <summary>Optional gift recipient email address.</summary>
    [EmailAddress(ErrorMessage = "Recipient email format is invalid.")]
    [MaxLength(160, ErrorMessage = "Recipient email cannot exceed 160 characters.")]
    public string? RecipientEmail { get; set; }

    /// <summary>Optional sender name.</summary>
    [MaxLength(120, ErrorMessage = "Sender name cannot exceed 120 characters.")]
    public string? SenderName { get; set; }

    /// <summary>Optional gift dedication note.</summary>
    [MaxLength(400, ErrorMessage = "Personal message cannot exceed 400 characters.")]
    public string? PersonalMessage { get; set; }

    /// <summary>UTC timestamp when the gift card was fully redeemed.</summary>
    public DateTime? RedeemedAtUtc { get; set; }

    /// <summary>Optional UTC expiration date.</summary>
    public DateTime? ExpiresAtUtc { get; set; }

    /// <summary>Issuing order navigation.</summary>
    public Order? Order { get; set; }

    /// <summary>Issuing order line navigation.</summary>
    public OrderItem? OrderItem { get; set; }

    /// <summary>Gets the face value in the currency matching <paramref name="language"/>.</summary>
    public decimal GetInitialAmount(Language language) => Money.Pick(InitialAmountUsd, InitialAmountAzn, language);

    /// <summary>Gets the remaining balance in the currency matching <paramref name="language"/>.</summary>
    public decimal GetRemainingBalance(Language language) => Money.Pick(RemainingBalanceUsd, RemainingBalanceAzn, language);

    /// <summary>Gets the formatted face value string.</summary>
    public string GetFormattedInitialAmount(Language language) => Money.Format(InitialAmountUsd, InitialAmountAzn, language);

    /// <summary>Gets the formatted remaining balance string.</summary>
    public string GetFormattedRemainingBalance(Language language) => Money.Format(RemainingBalanceUsd, RemainingBalanceAzn, language);
}
