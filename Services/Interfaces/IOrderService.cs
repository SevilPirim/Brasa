// File: Services/Interfaces/IOrderService.cs
using System.Threading;
using System.Threading.Tasks;
using Brasa.Domain.Enums;
using Brasa.Services.Common;
using Brasa.Services.DTOs;

namespace Brasa.Services.Interfaces;

/// <summary>
/// Handles authoritative server-side order pricing, checkout, gift card issuance, status progression, and tracking.
/// </summary>
public interface IOrderService
{
    /// <summary>
    /// Calculates server-side line totals, delivery fee, free-delivery progress, tip, and grand total without persisting.
    /// </summary>
    Task<Result<OrderQuoteResponseDto>> CalculateQuoteAsync(
        OrderQuoteRequest request,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Validates and persists a new delivery or pickup order with immutable EN/AZ price snapshots and generated gift cards.
    /// </summary>
    Task<Result<OrderDto>> CreateOrderAsync(
        CreateOrderRequest request,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves full order details and normalized live progression steps by order number ("BR-XXXXXX").
    /// </summary>
    Task<Result<OrderTrackingDto>> GetTrackingByNumberAsync(
        string orderNumber,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Advances an active order to its next fulfillment status and appends a status history entry.
    /// </summary>
    Task<Result<OrderDto>> AdvanceStatusAsync(
        string orderNumber,
        string changedBy = "Kitchen",
        CancellationToken cancellationToken = default);
}
