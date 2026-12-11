// File: Services/Interfaces/ICartService.cs
using System;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Domain.Enums;
using Brasa.Services.Common;
using Brasa.Services.DTOs;

namespace Brasa.Services.Interfaces;

/// <summary>
/// Cart query/mutation result carrying an optional newly issued anonymous guest cart token for header emission.
/// </summary>
public sealed record CartOperationResult(
    CartResponse Cart,
    Guid? GuestCartToken);

/// <summary>
/// Manages persistent customer and anonymous <c>X-Cart-Token</c> shopping carts, server-side repricing,
/// guest-to-customer merging, and transactional checkout.
/// </summary>
public interface ICartService
{
    /// <summary>
    /// Resolves the caller's active cart (creating a guest token when anonymous and omitted) and recalculates totals server-side.
    /// </summary>
    Task<Result<CartOperationResult>> GetCartAsync(
        int? userId,
        Guid? guestToken,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Validates dish availability, required meat doneness, side/add-on applicability, adds or merges an item, and returns updated totals.
    /// </summary>
    Task<Result<CartOperationResult>> AddItemAsync(
        int? userId,
        Guid? guestToken,
        AddCartItemRequest request,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates quantity, note, and customization options on an existing cart line and recalculates totals.
    /// </summary>
    Task<Result<CartOperationResult>> UpdateItemAsync(
        int? userId,
        Guid? guestToken,
        int cartItemId,
        UpdateCartItemRequest request,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes a specific line item from the caller's active cart.
    /// </summary>
    Task<Result<CartOperationResult>> RemoveItemAsync(
        int? userId,
        Guid? guestToken,
        int cartItemId,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Clears all items from the caller's active cart while preserving cart options.
    /// </summary>
    Task<Result<CartOperationResult>> ClearAsync(
        int? userId,
        Guid? guestToken,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates <see cref="OrderType"/> and gratuity <c>TipPercent</c> on the active cart and recalculates totals.
    /// </summary>
    Task<Result<CartOperationResult>> SetOptionsAsync(
        int? userId,
        Guid? guestToken,
        SetCartOptionsRequest request,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a digital gift card line to the caller's active cart using default or custom pricing.
    /// </summary>
    Task<Result<CartOperationResult>> AddGiftCardAsync(
        int? userId,
        Guid? guestToken,
        AddGiftCardRequest request,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Merges an anonymous guest cart into an authenticated customer cart.
    /// </summary>
    Task MergeGuestCartIntoUserAsync(
        int customerUserId,
        Guid guestCartToken,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes transactional checkout on the active cart: validates availability, options, address,
    /// delivery minimum, writes Order + OrderItems + OrderItemOptions + OrderStatusHistory + GiftCards + AuditLog,
    /// and marks the cart CheckedOut.
    /// </summary>
    Task<Result<CheckoutResponse>> CheckoutAsync(
        int? userId,
        Guid? guestToken,
        CheckoutRequest request,
        Language language,
        string? clientIp,
        CancellationToken cancellationToken = default);
}
