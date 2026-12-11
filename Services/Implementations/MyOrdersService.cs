// File: Services/Implementations/MyOrdersService.cs
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Data;
using Brasa.Domain.Entities;
using Brasa.Domain.Enums;
using Brasa.Services.Common;
using Brasa.Services.DTOs;
using Brasa.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Brasa.Services.Implementations;

/// <summary>
/// Manages authenticated customer order history, live tracking, <c>Received</c>-only cancellation, and cart reorder.
/// </summary>
public sealed class MyOrdersService : IMyOrdersService
{
    private const int MaxCartItemQuantity = 20;

    private readonly BrasaDbContext _db;
    private readonly ICartService _cartService;
    private readonly IAuditService _auditService;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new <see cref="MyOrdersService"/>.
    /// </summary>
    public MyOrdersService(
        BrasaDbContext db,
        ICartService cartService,
        IAuditService auditService,
        TimeProvider timeProvider)
    {
        _db = db;
        _cartService = cartService;
        _auditService = auditService;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task<Result<PagedCustomerOrdersResponse>> ListAsync(
        int userId,
        int page,
        int pageSize,
        Language language,
        CancellationToken cancellationToken = default)
    {
        int safePage = Math.Max(1, page);
        int safePageSize = Math.Clamp(pageSize, 1, 50);

        IQueryable<Order> baseQuery = _db.Orders
            .AsNoTracking()
            .Where(o => o.CustomerUserId == userId);

        int totalCount = await baseQuery.CountAsync(cancellationToken);

        List<Order> rows = await baseQuery
            .Include(o => o.Items)
                .ThenInclude(i => i.Options)
            .Include(o => o.StatusHistory.OrderBy(h => h.ChangedAtUtc))
            .Include(o => o.GiftCards)
            .OrderByDescending(o => o.CreatedAtUtc)
            .Skip((safePage - 1) * safePageSize)
            .Take(safePageSize)
            .ToListAsync(cancellationToken);

        IReadOnlyList<OrderDto> items = rows
            .Select(o => OrderService.MapOrder(o, language))
            .ToList();

        return Result<PagedCustomerOrdersResponse>.Success(
            new PagedCustomerOrdersResponse(safePage, safePageSize, totalCount, items));
    }

    /// <inheritdoc />
    public async Task<Result<OrderTrackingDto>> GetByOrderNumberAsync(
        int userId,
        string orderNumber,
        Language language,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(orderNumber))
        {
            return Result<OrderTrackingDto>.NotFound(
                LocalizedText.Pick("Order was not found.", "Sifariş tapılmadı.", language),
                "ORDER_NOT_FOUND");
        }

        string normalized = orderNumber.Trim().ToUpperInvariant();
        Order? order = await _db.Orders
            .AsNoTracking()
            .Include(o => o.Items)
                .ThenInclude(i => i.Options)
            .Include(o => o.StatusHistory.OrderBy(h => h.ChangedAtUtc))
            .Include(o => o.GiftCards)
            .FirstOrDefaultAsync(o => o.OrderNumber == normalized && o.CustomerUserId == userId, cancellationToken);

        if (order is null)
        {
            return Result<OrderTrackingDto>.NotFound(
                LocalizedText.Pick("Order was not found.", "Sifariş tapılmadı.", language),
                "ORDER_NOT_FOUND");
        }

        return Result<OrderTrackingDto>.Success(new OrderTrackingDto(
            OrderService.MapOrder(order, language),
            OrderService.BuildTrackingSteps(order, language)));
    }

    /// <inheritdoc />
    public async Task<Result<OrderTrackingDto>> CancelAsync(
        int userId,
        string orderNumber,
        CancelMyOrderRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(orderNumber))
        {
            return Result<OrderTrackingDto>.NotFound(
                LocalizedText.Pick("Order was not found.", "Sifariş tapılmadı.", language),
                "ORDER_NOT_FOUND");
        }

        string normalized = orderNumber.Trim().ToUpperInvariant();
        Order? order = await _db.Orders
            .Include(o => o.Items)
                .ThenInclude(i => i.Options)
            .Include(o => o.StatusHistory.OrderBy(h => h.ChangedAtUtc))
            .Include(o => o.GiftCards)
            .FirstOrDefaultAsync(o => o.OrderNumber == normalized && o.CustomerUserId == userId, cancellationToken);

        if (order is null)
        {
            return Result<OrderTrackingDto>.NotFound(
                LocalizedText.Pick("Order was not found.", "Sifariş tapılmadı.", language),
                "ORDER_NOT_FOUND");
        }

        if (order.Status == OrderStatus.Cancelled)
        {
            return Result<OrderTrackingDto>.Conflict(
                LocalizedText.Pick(
                    "This order has already been cancelled.",
                    "Bu sifariş artıq ləğv edilib.",
                    language),
                "ORDER_ALREADY_CANCELLED");
        }

        if (order.Status != OrderStatus.Received)
        {
            return Result<OrderTrackingDto>.Conflict(
                LocalizedText.Pick(
                    "Orders can only be cancelled while in Received status before hearth preparation starts.",
                    "Sifariş yalnız Qəbul edildi (Received) mərhələsində, hazırlıq başlamazdan əvvəl ləğv edilə bilər.",
                    language),
                "ORDER_CANCEL_NOT_ALLOWED");
        }

        DateTime utcNow = _timeProvider.GetUtcNow().UtcDateTime;
        string? normalizedReason = string.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason.Trim();

        order.Status = OrderStatus.Cancelled;
        order.CancelReason = normalizedReason;
        order.StatusHistory.Add(new OrderStatusHistory
        {
            Status = OrderStatus.Cancelled,
            ChangedAtUtc = utcNow,
            ChangedBy = order.CustomerEmail ?? order.CustomerName,
            NoteEn = normalizedReason is null ? "Cancelled by customer." : $"Cancelled by customer: {normalizedReason}",
            NoteAz = normalizedReason is null ? "Müştəri tərəfindən ləğv edildi." : $"Müştəri tərəfindən ləğv edildi: {normalizedReason}"
        });

        await _auditService.LogAsync(
            action: "CustomerOrderCancelled",
            entityName: nameof(Order),
            entityId: order.OrderNumber,
            details: new { order.OrderNumber, reason = normalizedReason },
            saveChanges: false,
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);

        return Result<OrderTrackingDto>.Success(new OrderTrackingDto(
            OrderService.MapOrder(order, language),
            OrderService.BuildTrackingSteps(order, language)));
    }

    /// <inheritdoc />
    public async Task<Result<CartResponse>> ReorderAsync(
        int userId,
        string orderNumber,
        Language language,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(orderNumber))
        {
            return Result<CartResponse>.NotFound(
                LocalizedText.Pick("Order was not found.", "Sifariş tapılmadı.", language),
                "ORDER_NOT_FOUND");
        }

        string normalized = orderNumber.Trim().ToUpperInvariant();
        Order? order = await _db.Orders
            .AsNoTracking()
            .Include(o => o.Items)
                .ThenInclude(i => i.Options)
            .FirstOrDefaultAsync(o => o.OrderNumber == normalized && o.CustomerUserId == userId, cancellationToken);

        if (order is null)
        {
            return Result<CartResponse>.NotFound(
                LocalizedText.Pick("Order was not found.", "Sifariş tapılmadı.", language),
                "ORDER_NOT_FOUND");
        }

        int[] itemIds = order.Items
            .Where(i => !i.IsGiftCard && i.MenuItemId.HasValue)
            .Select(i => i.MenuItemId!.Value)
            .Distinct()
            .ToArray();

        Dictionary<int, MenuItem> menuItemsById = itemIds.Length == 0
            ? new Dictionary<int, MenuItem>()
            : await _db.MenuItems
                .AsNoTracking()
                .Include(m => m.OptionLinks)
                    .ThenInclude(l => l.MenuItemOption)
                .Where(m => itemIds.Contains(m.Id))
                .ToDictionaryAsync(m => m.Id, cancellationToken);

        Cart? cart = await _db.Carts
            .Include(c => c.Items)
                .ThenInclude(i => i.AddOnOptions)
            .FirstOrDefaultAsync(c => c.CustomerUserId == userId && c.Status == CartStatus.Active, cancellationToken);

        DateTime utcNow = _timeProvider.GetUtcNow().UtcDateTime;
        if (cart is null)
        {
            cart = new Cart
            {
                CustomerUserId = userId,
                Language = language,
                Status = CartStatus.Active,
                OrderType = order.OrderType,
                TipPercent = order.TipPercent is 0 or 10 or 15 ? order.TipPercent : 0,
                UpdatedAtUtc = utcNow
            };
            _db.Carts.Add(cart);
        }

        var reorderWarnings = new List<string>();
        int addedLines = 0;

        foreach (OrderItem oldItem in order.Items)
        {
            if (oldItem.IsGiftCard)
            {
                decimal usd = oldItem.UnitPriceUsd > 0m ? oldItem.UnitPriceUsd : 50.00m;
                decimal azn = oldItem.UnitPriceAzn > 0m ? oldItem.UnitPriceAzn : 85.00m;
                cart.Items.Add(new CartItem
                {
                    MenuItemId = null,
                    IsGiftCard = true,
                    GiftCardAmountUsd = usd,
                    GiftCardAmountAzn = azn,
                    Quantity = Math.Clamp(oldItem.Quantity, 1, MaxCartItemQuantity),
                    Note = oldItem.SpecialInstructions
                });
                addedLines++;
                continue;
            }

            if (!oldItem.MenuItemId.HasValue ||
                !menuItemsById.TryGetValue(oldItem.MenuItemId.Value, out MenuItem? menuItem) ||
                !menuItem.IsAvailable)
            {
                string itemName = LocalizedText.Pick(oldItem.ItemNameEn, oldItem.ItemNameAz, language);
                reorderWarnings.Add(LocalizedText.Pick(
                    $"'{itemName}' is currently unavailable and was skipped.",
                    $"'{itemName}' hazırda mövcud deyil və səbətə əlavə edilmədi.",
                    language));
                continue;
            }

            Dictionary<int, MenuItemOptionLink> availableLinks = menuItem.OptionLinks
                .Where(l => l.MenuItemOption is { IsAvailable: true })
                .ToDictionary(l => l.MenuItemOptionId);

            int? donenessOptionId = null;
            int? sideOptionId = null;
            var addOnIds = new List<int>();

            foreach (OrderItemOption oldOpt in oldItem.Options)
            {
                if (!oldOpt.MenuItemOptionId.HasValue || !availableLinks.ContainsKey(oldOpt.MenuItemOptionId.Value))
                {
                    string optName = LocalizedText.Pick(oldOpt.OptionNameEn, oldOpt.OptionNameAz, language);
                    reorderWarnings.Add(LocalizedText.Pick(
                        $"Option '{optName}' for '{menuItem.GetName(language)}' is unavailable and was omitted.",
                        $"'{menuItem.GetName(language)}' üçün '{optName}' seçimi hazırda aktiv deyil və çıxarıldı.",
                        language));
                    continue;
                }

                int validOptId = oldOpt.MenuItemOptionId.Value;
                switch (oldOpt.OptionType)
                {
                    case OptionType.Doneness:
                        donenessOptionId ??= validOptId;
                        break;
                    case OptionType.Side:
                        sideOptionId ??= validOptId;
                        break;
                    case OptionType.AddOn:
                        if (!addOnIds.Contains(validOptId))
                        {
                            addOnIds.Add(validOptId);
                        }
                        break;
                }
            }

            bool requiresDoneness = menuItem.ApplicableOptionKind == OptionApplicability.Meat ||
                availableLinks.Values.Any(l => l.MenuItemOption!.OptionType == OptionType.Doneness);

            if (requiresDoneness && !donenessOptionId.HasValue)
            {
                MenuItemOptionLink? fallbackDoneness = availableLinks.Values
                    .Where(l => l.MenuItemOption!.OptionType == OptionType.Doneness)
                    .OrderByDescending(l => l.IsDefault)
                    .ThenBy(l => l.MenuItemOption!.SortOrder)
                    .FirstOrDefault();

                if (fallbackDoneness is null)
                {
                    reorderWarnings.Add(LocalizedText.Pick(
                        $"'{menuItem.GetName(language)}' lacks available doneness options and was skipped.",
                        $"'{menuItem.GetName(language)}' üçün aktiv bişmə dərəcəsi olmadığından əlavə edilmədi.",
                        language));
                    continue;
                }

                donenessOptionId = fallbackDoneness.MenuItemOptionId;
            }

            int clampedQty = Math.Clamp(oldItem.Quantity, 1, MaxCartItemQuantity);
            var newCartItem = new CartItem
            {
                MenuItemId = menuItem.Id,
                IsGiftCard = false,
                Quantity = clampedQty,
                Note = oldItem.SpecialInstructions,
                DonenessOptionId = donenessOptionId,
                SideOptionId = sideOptionId
            };

            foreach (int addOnId in addOnIds)
            {
                newCartItem.AddOnOptions.Add(new CartItemOption { MenuItemOptionId = addOnId });
            }

            cart.Items.Add(newCartItem);
            addedLines++;
        }

        cart.Language = language;
        cart.UpdatedAtUtc = utcNow;

        await _auditService.LogAsync(
            action: "CustomerOrderReordered",
            entityName: nameof(Order),
            entityId: order.OrderNumber,
            details: new { order.OrderNumber, addedLines, skippedCount = reorderWarnings.Count },
            saveChanges: false,
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);

        Result<CartOperationResult> cartResult = await _cartService.GetCartAsync(userId, null, language, cancellationToken);
        if (cartResult.IsFailure || cartResult.Value is null)
        {
            return Result<CartResponse>.Failure(
                cartResult.ErrorMessage ?? "Failed to reload cart after reorder.",
                cartResult.ErrorKind,
                cartResult.ErrorCode);
        }

        CartResponse response = cartResult.Value.Cart;
        List<string> mergedWarnings = reorderWarnings
            .Concat(response.Warnings)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        return Result<CartResponse>.Success(response with { Warnings = mergedWarnings });
    }
}
