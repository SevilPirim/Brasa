// File: Services/DTOs/OrderDtos.cs
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Brasa.Domain.Enums;

namespace Brasa.Services.DTOs;

/// <summary>
/// Client-submitted line item specification (identifiers and quantity only; prices are always resolved server-side).
/// </summary>
public sealed record OrderQuoteLineRequest
{
    /// <summary>Catalog dish ID when ordering a menu item; null for digital gift cards.</summary>
    public int? MenuItemId { get; init; }

    /// <summary>True when purchasing a digital gift card line.</summary>
    public bool IsGiftCard { get; init; }

    /// <summary>Requested quantity (1 to 99).</summary>
    [Range(1, 99, ErrorMessage = "Quantity must be between 1 and 99.")]
    public int Quantity { get; init; } = 1;

    /// <summary>IDs of selected customization options linked to the dish.</summary>
    public IReadOnlyList<int> SelectedOptionIds { get; init; } = Array.Empty<int>();

    /// <summary>Optional kitchen preparation note.</summary>
    [MaxLength(300, ErrorMessage = "Special instructions cannot exceed 300 characters.")]
    public string? SpecialInstructions { get; init; }

    /// <summary>Optional recipient name when <see cref="IsGiftCard"/> is true.</summary>
    [MaxLength(120)]
    public string? GiftCardRecipientName { get; init; }

    /// <summary>Optional recipient email when <see cref="IsGiftCard"/> is true.</summary>
    [EmailAddress(ErrorMessage = "Recipient email format is invalid.")]
    [MaxLength(160)]
    public string? GiftCardRecipientEmail { get; init; }

    /// <summary>Optional sender name when <see cref="IsGiftCard"/> is true.</summary>
    [MaxLength(120)]
    public string? GiftCardSenderName { get; init; }

    /// <summary>Optional dedication message when <see cref="IsGiftCard"/> is true.</summary>
    [MaxLength(400)]
    public string? GiftCardPersonalMessage { get; init; }
}

/// <summary>
/// Server-side pricing quote request for a shopping bag before checkout.
/// </summary>
public sealed record OrderQuoteRequest
{
    /// <summary>Fulfillment type (Delivery or Pickup).</summary>
    public OrderType OrderType { get; init; }

    /// <summary>Selected tip percentage (0, 10, or 15).</summary>
    [Range(0, 100, ErrorMessage = "Tip percentage must be 0, 10, or 15.")]
    public int TipPercent { get; init; }

    /// <summary>Cart line items to price.</summary>
    [Required(ErrorMessage = "Order items are required.")]
    public IReadOnlyList<OrderQuoteLineRequest> Items { get; init; } = Array.Empty<OrderQuoteLineRequest>();
}

/// <summary>
/// Full checkout request to create a persisted order.
/// </summary>
public sealed record CreateOrderRequest
{
    /// <summary>Fulfillment type (Delivery or Pickup).</summary>
    public OrderType OrderType { get; init; }

    /// <summary>Customer full name.</summary>
    [Required(ErrorMessage = "Customer name is required.")]
    [MaxLength(120, ErrorMessage = "Customer name cannot exceed 120 characters.")]
    public string CustomerName { get; init; } = string.Empty;

    /// <summary>Customer contact phone number.</summary>
    [Required(ErrorMessage = "Customer phone is required.")]
    [MaxLength(40, ErrorMessage = "Customer phone cannot exceed 40 characters.")]
    public string CustomerPhone { get; init; } = string.Empty;

    /// <summary>Optional customer email address.</summary>
    [EmailAddress(ErrorMessage = "Customer email format is invalid.")]
    [MaxLength(160, ErrorMessage = "Customer email cannot exceed 160 characters.")]
    public string? CustomerEmail { get; init; }

    /// <summary>Delivery destination address (required for Delivery orders).</summary>
    [MaxLength(300, ErrorMessage = "Delivery address cannot exceed 300 characters.")]
    public string? DeliveryAddress { get; init; }

    /// <summary>Optional courier or kitchen notes.</summary>
    [MaxLength(500, ErrorMessage = "Delivery notes cannot exceed 500 characters.")]
    public string? DeliveryNotes { get; init; }

    /// <summary>Tip percentage (0, 10, or 15).</summary>
    [Range(0, 100, ErrorMessage = "Tip percentage must be 0, 10, or 15.")]
    public int TipPercent { get; init; }

    /// <summary>Ordered items and options.</summary>
    [Required(ErrorMessage = "Order items are required.")]
    public IReadOnlyList<OrderQuoteLineRequest> Items { get; init; } = Array.Empty<OrderQuoteLineRequest>();
}

/// <summary>
/// Server-calculated checkout quote including free-delivery progress bar figures.
/// </summary>
public sealed record OrderQuoteResponseDto(
    Language Language,
    OrderType OrderType,
    bool MeetsDeliveryMinimum,
    decimal DeliveryMinimum,
    string FormattedDeliveryMinimum,
    bool QualifiesForFreeDelivery,
    decimal FreeDeliveryThreshold,
    string FormattedFreeDeliveryThreshold,
    decimal FreeDeliveryRemaining,
    string FormattedFreeDeliveryRemaining,
    int FreeDeliveryProgressPercent,
    int TipPercent,
    decimal Subtotal,
    string FormattedSubtotal,
    decimal DeliveryFee,
    string FormattedDeliveryFee,
    decimal Tip,
    string FormattedTip,
    decimal Total,
    string FormattedTotal,
    decimal SubtotalUsd,
    decimal SubtotalAzn,
    decimal DeliveryFeeUsd,
    decimal DeliveryFeeAzn,
    decimal TipUsd,
    decimal TipAzn,
    decimal TotalUsd,
    decimal TotalAzn,
    int EstimatedMinutes,
    IReadOnlyList<OrderLineDto> Lines);

/// <summary>
/// Selected option snapshot inside an order line.
/// </summary>
public sealed record OrderLineOptionDto(
    int? OptionId,
    OptionType OptionType,
    string Name,
    decimal ExtraPrice,
    string FormattedExtraPrice);

/// <summary>
/// Line item snapshot projection for quotes, receipts, and order tracking.
/// </summary>
public sealed record OrderLineDto(
    int Id,
    int? MenuItemId,
    bool IsGiftCard,
    string Name,
    string NameEn,
    string NameAz,
    int Quantity,
    decimal UnitPrice,
    string FormattedUnitPrice,
    decimal OptionsUnitPrice,
    decimal LineTotal,
    string FormattedLineTotal,
    string? SpecialInstructions,
    IReadOnlyList<OrderLineOptionDto> Options);

/// <summary>
/// Single status audit transition record.
/// </summary>
public sealed record OrderStatusHistoryDto(
    OrderStatus Status,
    DateTime ChangedAtUtc,
    string? ChangedBy,
    string? Note);

/// <summary>
/// Digital gift card summary attached to an order.
/// </summary>
public sealed record GiftCardDto(
    string Code,
    decimal InitialAmount,
    string FormattedInitialAmount,
    decimal RemainingBalance,
    string FormattedRemainingBalance,
    GiftCardStatus Status,
    string? RecipientName,
    string? RecipientEmail,
    string? SenderName,
    string? PersonalMessage);

/// <summary>
/// Complete persisted order projection.
/// </summary>
public sealed record OrderDto(
    int Id,
    string OrderNumber,
    OrderType OrderType,
    OrderStatus Status,
    Language Language,
    string CustomerName,
    string CustomerPhone,
    string? CustomerEmail,
    string? DeliveryAddress,
    string? DeliveryNotes,
    int TipPercent,
    decimal Subtotal,
    string FormattedSubtotal,
    decimal DeliveryFee,
    string FormattedDeliveryFee,
    decimal Tip,
    string FormattedTip,
    decimal Total,
    string FormattedTotal,
    int EstimatedMinutes,
    DateTime CreatedAtUtc,
    IReadOnlyList<OrderLineDto> Items,
    IReadOnlyList<OrderStatusHistoryDto> StatusHistory,
    IReadOnlyList<GiftCardDto> GiftCards);

/// <summary>
/// Step indicator for the live order tracker UI.
/// </summary>
public sealed record OrderTrackingStepDto(
    OrderStatus Status,
    string Label,
    bool IsCompleted,
    bool IsCurrent,
    DateTime? CompletedAtUtc);

/// <summary>
/// Live order tracking payload combining order details and normalized progression steps.
/// </summary>
public sealed record OrderTrackingDto(
    OrderDto Order,
    IReadOnlyList<OrderTrackingStepDto> Steps);
