// File: Services/Implementations/AdminOrdersApiService.cs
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
/// Admin REST API service for live kitchen board grouping, order advancement, staff cancellation, and JSON tickets.
/// </summary>
public sealed class AdminOrdersApiService : IAdminOrdersApiService
{
    private static readonly OrderStatus[] LiveStatuses =
    {
        OrderStatus.Received,
        OrderStatus.OnTheFire,
        OrderStatus.OnTheWay,
        OrderStatus.Packed
    };

    private static readonly OrderStatus[] TerminalStatuses =
    {
        OrderStatus.Delivered,
        OrderStatus.ReadyForPickup,
        OrderStatus.Cancelled
    };

    private readonly BrasaDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditService _auditService;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new <see cref="AdminOrdersApiService"/>.
    /// </summary>
    public AdminOrdersApiService(
        BrasaDbContext db,
        ICurrentUser currentUser,
        IAuditService auditService,
        TimeProvider timeProvider)
    {
        _db = db;
        _currentUser = currentUser;
        _auditService = auditService;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task<Result<AdminOrdersBoardApiResponse>> GetBoardAsync(
        OrderStatus? status,
        OrderType? orderType,
        string? search,
        int page,
        int pageSize,
        Language language,
        CancellationToken cancellationToken = default)
    {
        List<Order> liveOrders = await _db.Orders
            .AsNoTracking()
            .Include(o => o.Items)
                .ThenInclude(i => i.Options)
            .Include(o => o.StatusHistory.OrderBy(h => h.ChangedAtUtc))
            .Include(o => o.GiftCards)
            .Where(o => LiveStatuses.Contains(o.Status))
            .OrderBy(o => o.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        Dictionary<OrderStatus, IReadOnlyList<OrderDto>> board = LiveStatuses.ToDictionary(
            s => s,
            s => (IReadOnlyList<OrderDto>)liveOrders
                .Where(o => o.Status == s)
                .Select(o => OrderService.MapOrder(o, language))
                .ToList());

        IQueryable<Order> ledgerQuery = _db.Orders
            .AsNoTracking()
            .Include(o => o.Items)
                .ThenInclude(i => i.Options)
            .Include(o => o.StatusHistory.OrderBy(h => h.ChangedAtUtc))
            .Include(o => o.GiftCards);

        if (status.HasValue)
        {
            ledgerQuery = ledgerQuery.Where(o => o.Status == status.Value);
        }

        if (orderType.HasValue)
        {
            ledgerQuery = ledgerQuery.Where(o => o.OrderType == orderType.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim();
            ledgerQuery = ledgerQuery.Where(o =>
                o.OrderNumber.Contains(term) ||
                o.CustomerName.Contains(term) ||
                o.CustomerPhone.Contains(term));
        }

        PagedResult<OrderDto> paged = await ledgerQuery
            .OrderByDescending(o => o.CreatedAtUtc)
            .ToPagedResultAsync(page, pageSize, o => OrderService.MapOrder(o, language), maxPageSize: 100, cancellationToken);

        return Result<AdminOrdersBoardApiResponse>.Success(new AdminOrdersBoardApiResponse(board, paged));
    }

    /// <inheritdoc />
    public async Task<Result<OrderTrackingDto>> GetByIdAsync(
        int id,
        Language language,
        CancellationToken cancellationToken = default)
    {
        Order? order = await LoadFullOrderAsync(id, tracking: false, cancellationToken);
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
    public async Task<Result<OrderDto>> AdvanceStatusAsync(
        int id,
        Language language,
        CancellationToken cancellationToken = default)
    {
        Order? order = await LoadFullOrderAsync(id, tracking: true, cancellationToken);
        if (order is null)
        {
            return Result<OrderDto>.NotFound(
                LocalizedText.Pick("Order was not found.", "Sifariş tapılmadı.", language),
                "ORDER_NOT_FOUND");
        }

        OrderStatus previous = order.Status;
        OrderStatus? next = OrderService.GetNextStatus(order.OrderType, previous);
        if (next is null)
        {
            return Result<OrderDto>.Conflict(
                LocalizedText.Pick(
                    $"Order {order.OrderNumber} is already in terminal status {previous}.",
                    $"Sifariş {order.OrderNumber} artıq yekun {previous} statusundadır.",
                    language),
                "ORDER_TERMINAL_STATUS");
        }

        order.Status = next.Value;
        order.StatusHistory.Add(new OrderStatusHistory
        {
            Status = next.Value,
            ChangedAtUtc = _timeProvider.GetUtcNow().UtcDateTime,
            ChangedBy = _currentUser.UserName ?? "admin",
            NoteEn = OrderService.GetStatusNote(next.Value, Language.En),
            NoteAz = OrderService.GetStatusNote(next.Value, Language.Az)
        });

        await _auditService.LogAsync(
            action: "AdminOrderAdvanced",
            entityName: nameof(Order),
            entityId: order.OrderNumber,
            details: new { orderId = order.Id, from = previous.ToString(), to = next.Value.ToString() },
            saveChanges: false,
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        return Result<OrderDto>.Success(OrderService.MapOrder(order, language));
    }

    /// <inheritdoc />
    public async Task<Result<OrderDto>> CancelOrderAsync(
        int id,
        AdminCancelReasonRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        Order? order = await LoadFullOrderAsync(id, tracking: true, cancellationToken);
        if (order is null)
        {
            return Result<OrderDto>.NotFound(
                LocalizedText.Pick("Order was not found.", "Sifariş tapılmadı.", language),
                "ORDER_NOT_FOUND");
        }

        if (TerminalStatuses.Contains(order.Status))
        {
            return Result<OrderDto>.Conflict(
                LocalizedText.Pick(
                    $"Order {order.OrderNumber} cannot be cancelled from status {order.Status}.",
                    $"Sifariş {order.OrderNumber} {order.Status} statusundan ləğv edilə bilməz.",
                    language),
                "ORDER_TERMINAL_STATUS");
        }

        OrderStatus previous = order.Status;
        string normalizedReason = string.IsNullOrWhiteSpace(request.Reason)
            ? "Cancelled by restaurant staff."
            : request.Reason.Trim();

        order.Status = OrderStatus.Cancelled;
        order.CancelReason = normalizedReason;
        order.StatusHistory.Add(new OrderStatusHistory
        {
            Status = OrderStatus.Cancelled,
            ChangedAtUtc = _timeProvider.GetUtcNow().UtcDateTime,
            ChangedBy = _currentUser.UserName ?? "admin",
            NoteEn = normalizedReason,
            NoteAz = normalizedReason
        });

        await _auditService.LogAsync(
            action: "AdminOrderCancelled",
            entityName: nameof(Order),
            entityId: order.OrderNumber,
            details: new { orderId = order.Id, previous = previous.ToString(), reason = normalizedReason },
            saveChanges: false,
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        return Result<OrderDto>.Success(OrderService.MapOrder(order, language));
    }

    /// <inheritdoc />
    public async Task<Result<AdminOrderTicketDto>> GetTicketAsync(
        int id,
        Language language,
        CancellationToken cancellationToken = default)
    {
        Order? order = await LoadFullOrderAsync(id, tracking: false, cancellationToken);
        if (order is null)
        {
            return Result<AdminOrderTicketDto>.NotFound(
                LocalizedText.Pick("Order was not found.", "Sifariş tapılmadı.", language),
                "ORDER_NOT_FOUND");
        }

        string? brandName = await _db.RestaurantInfos
            .AsNoTracking()
            .Select(r => r.BrandName)
            .FirstOrDefaultAsync(cancellationToken);

        List<AdminOrderTicketLineDto> lines = order.Items
            .Select(i => new AdminOrderTicketLineDto(
                Quantity: i.Quantity,
                NameEn: i.ItemNameEn,
                NameAz: i.ItemNameAz,
                IsGiftCard: i.IsGiftCard,
                OptionsEn: i.Options.Select(o => o.OptionNameEn).ToList(),
                OptionsAz: i.Options.Select(o => o.OptionNameAz).ToList(),
                SpecialInstructions: i.SpecialInstructions,
                LineTotalUsd: i.LineTotalUsd,
                LineTotalAzn: i.LineTotalAzn))
            .ToList();

        return Result<AdminOrderTicketDto>.Success(new AdminOrderTicketDto(
            OrderId: order.Id,
            OrderNumber: order.OrderNumber,
            OrderType: order.OrderType,
            Status: order.Status,
            Language: order.Language,
            BrandName: brandName ?? "BRASA",
            PrintedAtUtc: _timeProvider.GetUtcNow().UtcDateTime,
            CreatedAtUtc: order.CreatedAtUtc,
            EstimatedMinutes: order.EstimatedMinutes,
            CustomerName: order.CustomerName,
            CustomerPhone: order.CustomerPhone,
            DeliveryAddress: order.DeliveryAddress,
            DeliveryNotes: order.DeliveryNotes,
            Items: lines,
            SubtotalUsd: order.SubtotalUsd,
            SubtotalAzn: order.SubtotalAzn,
            DeliveryFeeUsd: order.DeliveryFeeUsd,
            DeliveryFeeAzn: order.DeliveryFeeAzn,
            TipUsd: order.TipUsd,
            TipAzn: order.TipAzn,
            TotalUsd: order.TotalUsd,
            TotalAzn: order.TotalAzn,
            FormattedTotal: order.GetFormattedTotal(language)));
    }

    private Task<Order?> LoadFullOrderAsync(int id, bool tracking, CancellationToken cancellationToken)
    {
        IQueryable<Order> q = tracking ? _db.Orders : _db.Orders.AsNoTracking();
        return q
            .Include(o => o.Items)
                .ThenInclude(i => i.Options)
            .Include(o => o.StatusHistory.OrderBy(h => h.ChangedAtUtc))
            .Include(o => o.GiftCards)
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);
    }
}
