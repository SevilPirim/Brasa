// File: Areas/Admin/Services/AdminDashboardService.cs
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Areas.Admin.Models;
using Brasa.Data;
using Brasa.Domain.Entities;
using Brasa.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Brasa.Areas.Admin.Services;

/// <summary>
/// Loads operational dashboard KPIs and action queues from <see cref="BrasaDbContext"/>.
/// </summary>
public sealed class AdminDashboardService : IAdminDashboardService
{
    private static readonly OrderStatus[] TerminalOrderStatuses =
    {
        OrderStatus.Delivered,
        OrderStatus.ReadyForPickup,
        OrderStatus.Cancelled
    };

    private readonly BrasaDbContext _db;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new <see cref="AdminDashboardService"/>.
    /// </summary>
    public AdminDashboardService(BrasaDbContext db, TimeProvider timeProvider)
    {
        _db = db;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task<DashboardViewModel> GetDashboardAsync(CancellationToken cancellationToken = default)
    {
        DateOnly today = DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);

        List<Reservation> todayReservations = await _db.Reservations
            .AsNoTracking()
            .Include(r => r.Table)
            .Where(r => r.Date == today && r.Status != ReservationStatus.Cancelled)
            .OrderBy(r => r.TimeSlot)
            .ToListAsync(cancellationToken);

        List<Order> openOrders = await _db.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .Where(o => !TerminalOrderStatuses.Contains(o.Status))
            .OrderByDescending(o => o.CreatedAtUtc)
            .Take(12)
            .ToListAsync(cancellationToken);

        int openOrdersCount = await _db.Orders
            .AsNoTracking()
            .CountAsync(o => !TerminalOrderStatuses.Contains(o.Status), cancellationToken);

        List<Review> pendingReviews = await _db.Reviews
            .AsNoTracking()
            .Where(r => r.Status == ReviewStatus.Pending)
            .OrderByDescending(r => r.CreatedAtUtc)
            .Take(10)
            .ToListAsync(cancellationToken);

        int pendingReviewsCount = await _db.Reviews
            .AsNoTracking()
            .CountAsync(r => r.Status == ReviewStatus.Pending, cancellationToken);

        List<ContactMessage> unreadMessages = await _db.ContactMessages
            .AsNoTracking()
            .Where(m => !m.IsRead)
            .OrderByDescending(m => m.CreatedAtUtc)
            .Take(10)
            .ToListAsync(cancellationToken);

        int unreadMessagesCount = await _db.ContactMessages
            .AsNoTracking()
            .CountAsync(m => !m.IsRead, cancellationToken);

        int activeMenuItemsCount = await _db.MenuItems
            .AsNoTracking()
            .CountAsync(m => m.IsAvailable, cancellationToken);

        int activeTablesCount = await _db.RestaurantTables
            .AsNoTracking()
            .CountAsync(t => t.IsActive, cancellationToken);

        int subscribersCount = await _db.NewsletterSubscribers
            .AsNoTracking()
            .CountAsync(s => s.IsActive, cancellationToken);

        return new DashboardViewModel
        {
            TodayDate = today,
            TodayReservationsCount = todayReservations.Count,
            TodayGuestsCount = todayReservations.Sum(r => r.Guests),
            OpenOrdersCount = openOrdersCount,
            PendingReviewsCount = pendingReviewsCount,
            UnreadMessagesCount = unreadMessagesCount,
            ActiveMenuItemsCount = activeMenuItemsCount,
            ActiveTablesCount = activeTablesCount,
            SubscribersCount = subscribersCount,
            TodayReservations = todayReservations
                .Select(r => new DashboardReservationItem(
                    r.Id,
                    r.Code,
                    r.FormattedTimeSlot,
                    r.Guests,
                    r.Area,
                    r.Table?.Code,
                    r.GuestName,
                    r.Contact,
                    r.IsPrivateDining,
                    r.IsCounterTasting,
                    r.Status))
                .ToList(),
            OpenOrders = openOrders
                .Select(o => new DashboardOrderItem(
                    o.Id,
                    o.OrderNumber,
                    o.OrderType,
                    o.Status,
                    o.Language,
                    o.CustomerName,
                    o.GetFormattedTotal(o.Language),
                    o.Items.Sum(i => i.Quantity),
                    o.CreatedAtUtc))
                .ToList(),
            PendingReviews = pendingReviews
                .Select(r => new DashboardReviewItem(
                    r.Id,
                    r.AuthorName,
                    r.Rating,
                    r.Comment,
                    r.VisitDate,
                    r.Language,
                    r.CreatedAtUtc))
                .ToList(),
            UnreadMessages = unreadMessages
                .Select(m => new DashboardMessageItem(
                    m.Id,
                    m.Name,
                    m.Contact,
                    m.Subject,
                    m.Message.Length > 100 ? $"{m.Message[..100]}…" : m.Message,
                    m.CreatedAtUtc))
                .ToList()
        };
    }
}
