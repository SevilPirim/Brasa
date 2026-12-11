// File: Services/DTOs/CartDtos.cs
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Brasa.Domain.Enums;

namespace Brasa.Services.DTOs;

/// <summary>
/// Request payload to add a menu item with customizations to the active shopping cart.
/// </summary>
public sealed class AddCartItemRequest
{
    /// <summary>Target catalog menu item identifier.</summary>
    /// <example>7</example>
    [Range(1, int.MaxValue, ErrorMessage = "A valid menuItemId is required.")]
    public int MenuItemId { get; set; }

    /// <summary>Item quantity (between 1 and 20).</summary>
    /// <example>1</example>
    [Range(1, 20, ErrorMessage = "Quantity must be between 1 and 20.")]
    public int Quantity { get; set; } = 1;

    /// <summary>Optional special kitchen preparation note.</summary>
    /// <example>Sear heavy crust on outside</example>
    [MaxLength(300, ErrorMessage = "Note cannot exceed 300 characters.")]
    public string? Note { get; set; }

    /// <summary>Required doneness option ID for meat cuts; null otherwise.</summary>
    /// <example>2</example>
    public int? DonenessOptionId { get; set; }

    /// <summary>Optional complimentary side option ID.</summary>
    /// <example>5</example>
    public int? SideOptionId { get; set; }

    /// <summary>Optional list of paid add-on option IDs applicable to the dish.</summary>
    /// <example>[8]</example>
    public IReadOnlyList<int> AddOnOptionIds { get; set; } = Array.Empty<int>();
}

/// <summary>
/// Request payload to update quantity, note, and customization options on an existing cart line.
/// </summary>
public sealed class UpdateCartItemRequest
{
    /// <summary>Updated item quantity (between 1 and 20).</summary>
    /// <example>2</example>
    [Range(1, 20, ErrorMessage = "Quantity must be between 1 and 20.")]
    public int Quantity { get; set; } = 1;

    /// <summary>Updated kitchen preparation note.</summary>
    /// <example>Light peppercorn crust</example>
    [MaxLength(300, ErrorMessage = "Note cannot exceed 300 characters.")]
    public string? Note { get; set; }

    /// <summary>Updated doneness option ID (required for meat dishes).</summary>
    /// <example>3</example>
    public int? DonenessOptionId { get; set; }

    /// <summary>Updated optional side option ID.</summary>
    /// <example>6</example>
    public int? SideOptionId { get; set; }

    /// <summary>Updated list of paid add-on option IDs.</summary>
    /// <example>[8, 10]</example>
    public IReadOnlyList<int> AddOnOptionIds { get; set; } = Array.Empty<int>();
}

/// <summary>
/// Request payload to add a digital gift card line to the active cart.
/// </summary>
public sealed class AddGiftCardRequest
{
    /// <summary>When true, uses configured default GiftCardUsd ($50) / GiftCardAzn (85 ₼) amounts.</summary>
    /// <example>true</example>
    public bool UseDefaultAmount { get; set; } = true;

    /// <summary>Optional custom face value in active request currency when <see cref="UseDefaultAmount"/> is false (10..5000).</summary>
    /// <example>75</example>
    [Range(10.0, 5000.0, ErrorMessage = "Custom gift card amount must be between 10 and 5000.")]
    public decimal? Amount { get; set; }

    /// <summary>Number of gift cards to add (1 to 20).</summary>
    /// <example>1</example>
    [Range(1, 20, ErrorMessage = "Quantity must be between 1 and 20.")]
    public int Quantity { get; set; } = 1;

    /// <summary>Optional dedication or note attached to the gift card cart line.</summary>
    /// <example>Happy anniversary</example>
    [MaxLength(300, ErrorMessage = "Note cannot exceed 300 characters.")]
    public string? Note { get; set; }
}

/// <summary>
/// Request payload to update cart fulfillment mode and gratuity percentage.
/// </summary>
public sealed class SetCartOptionsRequest
{
    /// <summary>Fulfillment method (Delivery or Pickup).</summary>
    /// <example>Delivery</example>
    public OrderType OrderType { get; set; } = OrderType.Delivery;

    /// <summary>Gratuity percentage preset (0, 10, or 15).</summary>
    /// <example>10</example>
    [Range(0, 15, ErrorMessage = "TipPercent must be 0, 10, or 15.")]
    public int TipPercent { get; set; }
}

/// <summary>
/// Checkout request converting the caller's active cart into a persisted <c>Order</c>.
/// Saved <see cref="AddressId"/> requires authentication; guests may supply inline <see cref="Address"/> and <see cref="Phone"/>.
/// </summary>
public sealed class CheckoutRequest
{
    /// <summary>Optional fulfillment method override (defaults to cart option when omitted).</summary>
    /// <example>Delivery</example>
    public OrderType? OrderType { get; set; }

    /// <summary>Optional gratuity percentage override (0, 10, or 15; defaults to cart option when omitted).</summary>
    /// <example>10</example>
    [Range(0, 15, ErrorMessage = "TipPercent must be 0, 10, or 15.")]
    public int? TipPercent { get; set; }

    /// <summary>Recipient or ordering guest full name.</summary>
    /// <example>Aysel Hasanova</example>
    [Required(ErrorMessage = "Customer name is required.")]
    [MaxLength(120, ErrorMessage = "Customer name cannot exceed 120 characters.")]
    public string CustomerName { get; set; } = string.Empty;

    /// <summary>Contact phone number for order confirmation and courier arrival.</summary>
    /// <example>+994501112233</example>
    [Required(ErrorMessage = "Phone number is required.")]
    [MaxLength(40, ErrorMessage = "Phone number cannot exceed 40 characters.")]
    public string Phone { get; set; } = string.Empty;

    /// <summary>Optional receipt/gift-card email (defaults to signed-in user email when available).</summary>
    /// <example>aysel@brasa.test</example>
    [EmailAddress(ErrorMessage = "Email format is invalid.")]
    [MaxLength(160, ErrorMessage = "Email cannot exceed 160 characters.")]
    public string? Email { get; set; }

    /// <summary>Saved customer address ID (authenticated users only; mutually optional with inline <see cref="Address"/>).</summary>
    public int? AddressId { get; set; }

    /// <summary>Inline street/building delivery address when not using a saved <see cref="AddressId"/>.</summary>
    /// <example>42 Ember Promenade, Suite 4B</example>
    [MaxLength(300, ErrorMessage = "Address cannot exceed 300 characters.")]
    public string? Address { get; set; }

    /// <summary>Optional courier or kitchen instructions.</summary>
    /// <example>Call concierge at arrival.</example>
    [MaxLength(500, ErrorMessage = "Notes cannot exceed 500 characters.")]
    public string? Notes { get; set; }

    /// <summary>Payment method: CashOnDelivery, PayAtPickup, or CardOnDelivery.</summary>
    /// <example>CardOnDelivery</example>
    [Required(ErrorMessage = "Payment method is required.")]
    [MaxLength(32)]
    public string PaymentMethod { get; set; } = "CardOnDelivery";
}

/// <summary>
/// Selected option line displayed inside a <see cref="CartItemDto"/>.
/// </summary>
public sealed record CartItemOptionDto(
    int Id,
    OptionType OptionType,
    string Name,
    decimal ExtraPrice,
    string FormattedExtraPrice);

/// <summary>
/// Server-priced line item inside a <see cref="CartResponse"/>.
/// </summary>
public sealed record CartItemDto(
    int Id,
    int? MenuItemId,
    string Name,
    string? ImageUrl,
    int Quantity,
    decimal UnitPrice,
    decimal LineTotal,
    IReadOnlyList<CartItemOptionDto> Options,
    string? Note,
    bool IsGiftCard);

/// <summary>
/// Authoritative server-calculated shopping cart state returned by <c>/api/cart</c>.
/// </summary>
public sealed record CartResponse(
    int CartId,
    IReadOnlyList<CartItemDto> Items,
    int ItemCount,
    decimal Subtotal,
    decimal DeliveryFee,
    decimal FreeDeliveryThreshold,
    decimal FreeDeliveryRemaining,
    int FreeDeliveryProgressPercent,
    int TipPercent,
    decimal TipAmount,
    decimal Total,
    decimal SubtotalUsd,
    decimal SubtotalAzn,
    decimal DeliveryFeeUsd,
    decimal DeliveryFeeAzn,
    decimal TipUsd,
    decimal TipAzn,
    decimal TotalUsd,
    decimal TotalAzn,
    string CurrencySymbol,
    OrderType OrderType,
    bool MeetsMinimum,
    decimal MinimumDelivery,
    int EtaMinutes,
    IReadOnlyList<string> Warnings,
    Language Language);

/// <summary>
/// Response returned after transactional checkout from the active cart.
/// </summary>
public sealed record CheckoutResponse(
    string OrderNumber,
    DateTime EtaUtc,
    decimal Total,
    decimal TotalUsd,
    decimal TotalAzn,
    string FormattedTotal,
    string CurrencySymbol,
    OrderStatus Status,
    int EstimatedMinutes,
    string PaymentMethod,
    IReadOnlyList<string> GiftCardCodes);
