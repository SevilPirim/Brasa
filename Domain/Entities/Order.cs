// File: Domain/Entities/Order.cs
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Brasa.Domain.Enums;

namespace Brasa.Domain.Entities;

/// <summary>
/// Online delivery or pickup order with immutable dual-currency totals and line-item snapshots.
/// </summary>
public class Order : BaseEntity
{
    /// <summary>Unique order tracking number ("BR-" + 6 digits).</summary>
    [Required(ErrorMessage = "Order number is required.")]
    [MaxLength(16, ErrorMessage = "Order number cannot exceed 16 characters.")]
    public string OrderNumber { get; set; } = string.Empty;

    /// <summary>Fulfillment method (Delivery or Pickup).</summary>
    public OrderType OrderType { get; set; }

    /// <summary>Current kitchen/fulfillment lifecycle state.</summary>
    public OrderStatus Status { get; set; } = OrderStatus.Received;

    /// <summary>Language and currency context selected at checkout.</summary>
    public Language Language { get; set; } = Language.En;

    /// <summary>Customer full name.</summary>
    [Required(ErrorMessage = "Customer name is required.")]
    [MaxLength(120, ErrorMessage = "Customer name cannot exceed 120 characters.")]
    public string CustomerName { get; set; } = string.Empty;

    /// <summary>Customer contact phone number.</summary>
    [Required(ErrorMessage = "Customer phone is required.")]
    [MaxLength(40, ErrorMessage = "Customer phone cannot exceed 40 characters.")]
    public string CustomerPhone { get; set; } = string.Empty;

    /// <summary>Optional customer email address for receipts or digital gift cards.</summary>
    [EmailAddress(ErrorMessage = "Customer email format is invalid.")]
    [MaxLength(160, ErrorMessage = "Customer email cannot exceed 160 characters.")]
    public string? CustomerEmail { get; set; }

    /// <summary>Street/building delivery address (required for Delivery orders).</summary>
    [MaxLength(300, ErrorMessage = "Delivery address cannot exceed 300 characters.")]
    public string? DeliveryAddress { get; set; }

    /// <summary>Optional courier or kitchen notes.</summary>
    [MaxLength(500, ErrorMessage = "Delivery notes cannot exceed 500 characters.")]
    public string? DeliveryNotes { get; set; }

    /// <summary>Selected gratuity percentage (0, 10, or 15).</summary>
    [Range(0, 100, ErrorMessage = "Tip percentage must be between 0 and 100.")]
    public int TipPercent { get; set; }

    /// <summary>Items subtotal in USD.</summary>
    [Range(typeof(decimal), "0.00", "1000000.00", ErrorMessage = "USD subtotal cannot be negative.")]
    [Column(TypeName = "decimal(18,2)")]
    public decimal SubtotalUsd { get; set; }

    /// <summary>Items subtotal in AZN.</summary>
    [Range(typeof(decimal), "0.00", "2000000.00", ErrorMessage = "AZN subtotal cannot be negative.")]
    [Column(TypeName = "decimal(18,2)")]
    public decimal SubtotalAzn { get; set; }

    /// <summary>Delivery fee in USD (0 for pickup or qualifying free-delivery orders).</summary>
    [Range(typeof(decimal), "0.00", "10000.00", ErrorMessage = "USD delivery fee cannot be negative.")]
    [Column(TypeName = "decimal(18,2)")]
    public decimal DeliveryFeeUsd { get; set; }

    /// <summary>Delivery fee in AZN (0 for pickup or qualifying free-delivery orders).</summary>
    [Range(typeof(decimal), "0.00", "20000.00", ErrorMessage = "AZN delivery fee cannot be negative.")]
    [Column(TypeName = "decimal(18,2)")]
    public decimal DeliveryFeeAzn { get; set; }

    /// <summary>Calculated gratuity amount in USD.</summary>
    [Range(typeof(decimal), "0.00", "100000.00", ErrorMessage = "USD tip cannot be negative.")]
    [Column(TypeName = "decimal(18,2)")]
    public decimal TipUsd { get; set; }

    /// <summary>Calculated gratuity amount in AZN.</summary>
    [Range(typeof(decimal), "0.00", "200000.00", ErrorMessage = "AZN tip cannot be negative.")]
    [Column(TypeName = "decimal(18,2)")]
    public decimal TipAzn { get; set; }

    /// <summary>Grand total (Subtotal + DeliveryFee + Tip) in USD.</summary>
    [Range(typeof(decimal), "0.00", "1200000.00", ErrorMessage = "USD total cannot be negative.")]
    [Column(TypeName = "decimal(18,2)")]
    public decimal TotalUsd { get; set; }

    /// <summary>Grand total (Subtotal + DeliveryFee + Tip) in AZN.</summary>
    [Range(typeof(decimal), "0.00", "2400000.00", ErrorMessage = "AZN total cannot be negative.")]
    [Column(TypeName = "decimal(18,2)")]
    public decimal TotalAzn { get; set; }

    /// <summary>Estimated preparation or delivery duration in minutes.</summary>
    [Range(0, 600, ErrorMessage = "Estimated minutes must be between 0 and 600.")]
    public int EstimatedMinutes { get; set; }

    /// <summary>Optional reason recorded if the order is cancelled.</summary>
    [MaxLength(400, ErrorMessage = "Cancellation reason cannot exceed 400 characters.")]
    public string? CancelReason { get; set; }

    /// <summary>Optional registered customer user identifier when placed by an authenticated guest.</summary>
    public int? CustomerUserId { get; set; }

    /// <summary>Optional registered customer navigation.</summary>
    public ApplicationUser? CustomerUser { get; set; }

    /// <summary>Ordered line items.</summary>
    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();

    /// <summary>Chronological status audit trail entries.</summary>
    public ICollection<OrderStatusHistory> StatusHistory { get; set; } = new List<OrderStatusHistory>();

    /// <summary>Digital gift cards issued as part of this order.</summary>
    public ICollection<GiftCard> GiftCards { get; set; } = new List<GiftCard>();

    /// <summary>Gets the subtotal in the currency matching <paramref name="language"/>.</summary>
    public decimal GetSubtotal(Language language) => Money.Pick(SubtotalUsd, SubtotalAzn, language);

    /// <summary>Gets the delivery fee in the currency matching <paramref name="language"/>.</summary>
    public decimal GetDeliveryFee(Language language) => Money.Pick(DeliveryFeeUsd, DeliveryFeeAzn, language);

    /// <summary>Gets the tip amount in the currency matching <paramref name="language"/>.</summary>
    public decimal GetTip(Language language) => Money.Pick(TipUsd, TipAzn, language);

    /// <summary>Gets the grand total in the currency matching <paramref name="language"/>.</summary>
    public decimal GetTotal(Language language) => Money.Pick(TotalUsd, TotalAzn, language);

    /// <summary>Gets the formatted subtotal string.</summary>
    public string GetFormattedSubtotal(Language language) => Money.Format(SubtotalUsd, SubtotalAzn, language);

    /// <summary>Gets the formatted delivery fee string.</summary>
    public string GetFormattedDeliveryFee(Language language) => Money.Format(DeliveryFeeUsd, DeliveryFeeAzn, language);

    /// <summary>Gets the formatted tip string.</summary>
    public string GetFormattedTip(Language language) => Money.Format(TipUsd, TipAzn, language);

    /// <summary>Gets the formatted grand total string.</summary>
    public string GetFormattedTotal(Language language) => Money.Format(TotalUsd, TotalAzn, language);
}
