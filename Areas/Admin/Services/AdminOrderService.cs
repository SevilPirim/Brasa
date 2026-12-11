// File: Areas/Admin/Services/AdminOrderService.cs
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Areas.Admin.Models;
using Brasa.Data;
using Brasa.Domain.Entities;
using Brasa.Domain.Enums;
using Brasa.Services.Common;
using Brasa.Services.DTOs;
using Brasa.Services.Implementations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Brasa.Areas.Admin.Services;

/// <summary>
/// Implements Admin order live status board, step progression, cancellation, and ticket projection.
/// </summary>
public sealed class AdminOrderService : IAdminOrderService
{
    private static readonly OrderStatus[] LiveBoardStatuses =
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
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<AdminOrderService> _logger;

    /// <summary>
    /// Initializes a new <see cref="AdminOrderService"/>.
    /// </summary>
    public AdminOrderService(
        BrasaDbContext db,
        TimeProvider timeProvider,
        ILogger<AdminOrderService> logger)
    {
        _db = db;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<AdminOrdersViewModel> GetOrdersAsync(
        OrderStatus? status,
        OrderType? orderType,
        string? search,
        int page = 1,
        int pageSize = 15,
        CancellationToken cancellationToken = default)
    {
        int safePage = Math.Max(1, page);
        int safePageSize = Math.Clamp(pageSize, 5, 50);

        List<Order> liveOrders = await _db.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .Where(o => LiveBoardStatuses.Contains(o.Status))
            .OrderBy(o => o.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        Dictionary<OrderStatus, IReadOnlyList<AdminOrderRow>> board = LiveBoardStatuses.ToDictionary(
            st => st,
            st => (IReadOnlyList<AdminOrderRow>)liveOrders
                .Where(o => o.Status == st)
                .Select(MapOrderRow)
                .ToList());

        IQueryable<Order> ledgerQuery = _db.Orders
            .AsNoTracking()
            .Include(o => o.Items);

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

        int totalCount = await ledgerQuery.CountAsync(cancellationToken);
        List<Order> pageOrders = await ledgerQuery
            .OrderByDescending(o => o.CreatedAtUtc)
            .Skip((safePage - 1) * safePageSize)
            .Take(safePageSize)
            .ToListAsync(cancellationToken);

        return new AdminOrdersViewModel
        {
            Status = status,
            OrderType = orderType,
            Search = search,
            LiveBoard = board,
            Orders = new PagedResult<AdminOrderRow>
            {
                Page = safePage,
                PageSize = safePageSize,
                TotalCount = totalCount,
                Items = pageOrders.Select(MapOrderRow).ToList()
            }
        };
    }

    /// <inheritdoc />
    public async Task<Result<OrderStatus>> AdvanceStatusAsync(
        int id,
        string actor,
        CancellationToken cancellationToken = default)
    {
        Order? order = await _db.Orders
            .Include(o => o.StatusHistory)
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

        if (order is null)
        {
            return Result<OrderStatus>.NotFound("Order not found.");
        }

        OrderStatus previous = order.Status;
        OrderStatus? next = OrderService.GetNextStatus(order.OrderType, previous);
        if (next is null)
        {
            return Result<OrderStatus>.Conflict($"Order {order.OrderNumber} is already in terminal status {previous}.");
        }

        order.Status = next.Value;
        order.StatusHistory.Add(new OrderStatusHistory
        {
            Status = next.Value,
            ChangedAtUtc = _timeProvider.GetUtcNow().UtcDateTime,
            ChangedBy = actor,
            NoteEn = OrderService.GetStatusNote(next.Value, Language.En),
            NoteAz = OrderService.GetStatusNote(next.Value, Language.Az)
        });

        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "ADMIN_AUDIT Actor={Actor} Action=OrderAdvanced EntityId={Id} OrderNumber={OrderNumber} From={From} To={To}",
            actor, order.Id, order.OrderNumber, previous, next.Value);

        return Result<OrderStatus>.Success(next.Value);
    }

    /// <inheritdoc />
    public async Task<Result> CancelOrderAsync(
        int id,
        string? reason,
        string actor,
        CancellationToken cancellationToken = default)
    {
        Order? order = await _db.Orders
            .Include(o => o.StatusHistory)
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

        if (order is null)
        {
            return Result.NotFound("Order not found.");
        }

        if (TerminalStatuses.Contains(order.Status))
        {
            return Result.Conflict($"Order {order.OrderNumber} cannot be cancelled from status {order.Status}.");
        }

        OrderStatus previous = order.Status;
        order.Status = OrderStatus.Cancelled;
        order.CancelReason = string.IsNullOrWhiteSpace(reason) ? "Cancelled by restaurant staff." : reason.Trim();

        order.StatusHistory.Add(new OrderStatusHistory
        {
            Status = OrderStatus.Cancelled,
            ChangedAtUtc = _timeProvider.GetUtcNow().UtcDateTime,
            ChangedBy = actor,
            NoteEn = order.CancelReason,
            NoteAz = order.CancelReason
        });

        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "ADMIN_AUDIT Actor={Actor} Action=OrderCancelled EntityId={Id} OrderNumber={OrderNumber} Previous={Previous} Reason={Reason}",
            actor, order.Id, order.OrderNumber, previous, order.CancelReason);

        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result<OrderDto>> GetOrderTicketAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        Order? order = await _db.Orders
            .AsNoTracking()
            .Include(o => o.Items)
                .ThenInclude(i => i.Options)
            .Include(o => o.StatusHistory.OrderBy(h => h.ChangedAtUtc))
            .Include(o => o.GiftCards)
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

        if (order is null)
        {
            return Result<OrderDto>.NotFound("Order not found.");
        }

        Language lang = order.Language;
        var dto = new OrderDto(
            order.Id,
            order.OrderNumber,
            order.OrderType,
            order.Status,
            lang,
            order.CustomerName,
            order.CustomerPhone,
            order.CustomerEmail,
            order.DeliveryAddress,
            order.DeliveryNotes,
            order.TipPercent,
            order.GetSubtotal(lang),
            order.GetFormattedSubtotal(lang),
            order.GetDeliveryFee(lang),
            order.GetFormattedDeliveryFee(lang),
            order.GetTip(lang),
            order.GetFormattedTip(lang),
            order.GetTotal(lang),
            order.GetFormattedTotal(lang),
            order.EstimatedMinutes,
            order.CreatedAtUtc,
            order.Items.Select(i => new OrderLineDto(
                i.Id,
                i.MenuItemId,
                i.IsGiftCard,
                i.GetName(lang),
                i.ItemNameEn,
                i.ItemNameAz,
                i.Quantity,
                i.GetUnitPrice(lang),
                i.GetFormattedUnitPrice(lang),
                i.GetOptionsUnitPrice(lang),
                i.GetLineTotal(lang),
                i.GetFormattedLineTotal(lang),
                i.SpecialInstructions,
                i.Options.Select(o => new OrderLineOptionDto(
                    o.MenuItemOptionId,
                    o.OptionType,
                    o.GetName(lang),
                    o.GetExtraPrice(lang),
                    o.GetFormattedExtraPrice(lang))).ToList())).ToList(),
            order.StatusHistory.OrderBy(h => h.ChangedAtUtc).Select(h => new OrderStatusHistoryDto(
                h.Status,
                h.ChangedAtUtc,
                h.ChangedBy,
                h.GetNote(lang))).ToList(),
            order.GiftCards.Select(g => new GiftCardDto(
                g.Code,
                g.GetInitialAmount(lang),
                g.GetFormattedInitialAmount(lang),
                g.GetRemainingBalance(lang),
                g.GetFormattedRemainingBalance(lang),
                g.Status,
                g.RecipientName,
                g.RecipientEmail,
                g.SenderName,
                g.PersonalMessage)).ToList());

        return Result<OrderDto>.Success(dto);
    }

    private static AdminOrderRow MapOrderRow(Order order)
    {
        string summary = string.Join(", ", order.Items.Select(i => $"{i.Quantity}× {i.ItemNameEn}"));
        if (summary.Length > 90)
        {
            summary = $"{summary[..90]}…";
        }

        return new AdminOrderRow(
            order.Id,
            order.OrderNumber,
            order.OrderType,
            order.Status,
            order.Language,
            order.CustomerName,
            order.CustomerPhone,
            order.DeliveryAddress,
            order.GetFormattedTotal(order.Language),
            order.Items.Sum(i => i.Quantity),
            summary,
            OrderService.GetNextStatus(order.OrderType, order.Status),
            order.CreatedAtUtc);
    }
}
