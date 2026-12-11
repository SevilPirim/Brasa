// File: Services/Implementations/AdminDashboardApiService.cs
using System;
using System.Collections.Generic;
using System.Globalization;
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
/// Provides live dashboard metrics, reservation/revenue/rating trend series, top dishes, and audit feed for Admin API.
/// </summary>
public sealed class AdminDashboardApiService : IAdminDashboardApiService
{
    private static readonly OrderStatus[] OpenOrderStatuses =
    {
        OrderStatus.Received,
        OrderStatus.OnTheFire,
        OrderStatus.OnTheWay,
        OrderStatus.Packed
    };

    private readonly BrasaDbContext _db;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new <see cref="AdminDashboardApiService"/>.
    /// </summary>
    public AdminDashboardApiService(BrasaDbContext db, TimeProvider timeProvider)
    {
        _db = db;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task<Result<AdminDashboardSummaryDto>> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        DateTime utcNow = _timeProvider.GetUtcNow().UtcDateTime;
        DateTime todayUtcStart = utcNow.Date;
        DateTime tomorrowUtcStart = todayUtcStart.AddDays(1);
        DateTime weekAgoUtc = utcNow.AddDays(-7);

        DateOnly todayLocal = DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);
        DateOnly nextWeekEnd = todayLocal.AddDays(7);

        int todayReservations = await _db.Reservations
            .AsNoTracking()
            .CountAsync(r => r.Date == todayLocal && r.Status != ReservationStatus.Cancelled, cancellationToken);

        int upcoming7Days = await _db.Reservations
            .AsNoTracking()
            .CountAsync(
                r => r.Date > todayLocal && r.Date <= nextWeekEnd && r.Status == ReservationStatus.Confirmed,
                cancellationToken);

        int cancelledToday = await _db.Reservations
            .AsNoTracking()
            .CountAsync(
                r => (r.CancelledAtUtc != null && r.CancelledAtUtc >= todayUtcStart && r.CancelledAtUtc < tomorrowUtcStart) ||
                     (r.Status == ReservationStatus.Cancelled && r.Date == todayLocal && r.CancelledAtUtc == null),
                cancellationToken);

        Dictionary<OrderStatus, int> groupedOpen = await _db.Orders
            .AsNoTracking()
            .Where(o => OpenOrderStatuses.Contains(o.Status))
            .GroupBy(o => o.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Status, x => x.Count, cancellationToken);

        Dictionary<OrderStatus, int> openByStatus = OpenOrderStatuses.ToDictionary(
            s => s,
            s => groupedOpen.GetValueOrDefault(s, 0));

        var todayRevenueRows = await _db.Orders
            .AsNoTracking()
            .Where(o => o.CreatedAtUtc >= todayUtcStart &&
                        o.CreatedAtUtc < tomorrowUtcStart &&
                        o.Status != OrderStatus.Cancelled)
            .Select(o => new { o.TotalUsd, o.TotalAzn })
            .ToListAsync(cancellationToken);

        decimal todayUsd = todayRevenueRows.Sum(x => x.TotalUsd);
        decimal todayAzn = todayRevenueRows.Sum(x => x.TotalAzn);

        int pendingReviews = await _db.Reviews
            .AsNoTracking()
            .CountAsync(r => r.Status == ReviewStatus.Pending, cancellationToken);

        int pendingReplies = await _db.ReviewReplies
            .AsNoTracking()
            .CountAsync(rr => rr.Status == ReviewStatus.Pending, cancellationToken);

        int unreadMessages = await _db.ContactMessages
            .AsNoTracking()
            .CountAsync(m => !m.IsRead, cancellationToken);

        int newSubscribersWeek = await _db.NewsletterSubscribers
            .AsNoTracking()
            .CountAsync(s => s.IsActive && s.SubscribedAtUtc >= weekAgoUtc, cancellationToken);

        return Result<AdminDashboardSummaryDto>.Success(new AdminDashboardSummaryDto(
            TodayReservationsCount: todayReservations,
            Upcoming7DaysCount: upcoming7Days,
            CancelledTodayCount: cancelledToday,
            OpenOrdersByStatus: openByStatus,
            TodayRevenueUsd: todayUsd,
            TodayRevenueAzn: todayAzn,
            PendingReviewsCount: pendingReviews,
            PendingRepliesCount: pendingReplies,
            UnreadMessagesCount: unreadMessages,
            NewSubscribersThisWeekCount: newSubscribersWeek));
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<ReservationTrendPointDto>>> GetReservationsTrendAsync(
        int days,
        CancellationToken cancellationToken = default)
    {
        int safeDays = Math.Clamp(days, 1, 90);
        DateOnly endDate = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);
        DateOnly startDate = endDate.AddDays(-(safeDays - 1));
        DateTime startUtc = startDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        var rows = await _db.Reservations
            .AsNoTracking()
            .Where(r => (r.Date >= startDate && r.Date <= endDate) ||
                        r.CreatedAtUtc >= startUtc ||
                        (r.CancelledAtUtc != null && r.CancelledAtUtc >= startUtc))
            .Select(r => new
            {
                r.Date,
                r.Status,
                r.CreatedAtUtc,
                r.CancelledAtUtc
            })
            .ToListAsync(cancellationToken);

        var points = new List<ReservationTrendPointDto>(safeDays);
        for (int i = 0; i < safeDays; i++)
        {
            DateOnly day = startDate.AddDays(i);
            int created = rows.Count(r => DateOnly.FromDateTime(r.CreatedAtUtc) == day);
            int cancelled = rows.Count(r =>
                r.Status == ReservationStatus.Cancelled &&
                ((r.CancelledAtUtc.HasValue && DateOnly.FromDateTime(r.CancelledAtUtc.Value) == day) ||
                 (!r.CancelledAtUtc.HasValue && r.Date == day)));
            int completed = rows.Count(r => r.Status == ReservationStatus.Completed && r.Date == day);
            int noShow = rows.Count(r => r.Status == ReservationStatus.NoShow && r.Date == day);

            points.Add(new ReservationTrendPointDto(day, created, cancelled, completed, noShow));
        }

        return Result<IReadOnlyList<ReservationTrendPointDto>>.Success(points);
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<RevenueTrendPointDto>>> GetRevenueTrendAsync(
        int days,
        CancellationToken cancellationToken = default)
    {
        int safeDays = Math.Clamp(days, 1, 365);
        DateOnly endDate = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);
        DateOnly startDate = endDate.AddDays(-(safeDays - 1));
        DateTime startUtc = startDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        var orders = await _db.Orders
            .AsNoTracking()
            .Where(o => o.Status != OrderStatus.Cancelled && o.CreatedAtUtc >= startUtc)
            .Select(o => new { o.CreatedAtUtc, o.TotalUsd, o.TotalAzn })
            .ToListAsync(cancellationToken);

        Dictionary<DateOnly, (int Count, decimal Usd, decimal Azn)> byDay = orders
            .GroupBy(o => DateOnly.FromDateTime(o.CreatedAtUtc))
            .ToDictionary(
                g => g.Key,
                g => (g.Count(), g.Sum(x => x.TotalUsd), g.Sum(x => x.TotalAzn)));

        var points = new List<RevenueTrendPointDto>(safeDays);
        for (int i = 0; i < safeDays; i++)
        {
            DateOnly day = startDate.AddDays(i);
            (int count, decimal usd, decimal azn) = byDay.GetValueOrDefault(day, (0, 0m, 0m));
            points.Add(new RevenueTrendPointDto(day, count, usd, azn));
        }

        return Result<IReadOnlyList<RevenueTrendPointDto>>.Success(points);
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<TopDishDto>>> GetTopDishesAsync(
        int take,
        Language language,
        CancellationToken cancellationToken = default)
    {
        int safeTake = Math.Clamp(take, 1, 50);

        var rows = await _db.OrderItems
            .AsNoTracking()
            .Where(i => !i.IsGiftCard &&
                        i.MenuItemId != null &&
                        i.Order != null &&
                        i.Order.Status != OrderStatus.Cancelled)
            .GroupBy(i => new
            {
                MenuItemId = i.MenuItemId!.Value,
                i.ItemNameEn,
                i.ItemNameAz
            })
            .Select(g => new
            {
                g.Key.MenuItemId,
                g.Key.ItemNameEn,
                g.Key.ItemNameAz,
                TotalQuantity = g.Sum(x => x.Quantity),
                RevenueUsd = g.Sum(x => x.LineTotalUsd),
                RevenueAzn = g.Sum(x => x.LineTotalAzn)
            })
            .OrderByDescending(x => x.TotalQuantity)
            .ThenByDescending(x => x.RevenueUsd)
            .Take(safeTake)
            .ToListAsync(cancellationToken);

        IReadOnlyList<TopDishDto> dtos = rows
            .Select(x => new TopDishDto(
                MenuItemId: x.MenuItemId,
                Name: LocalizedText.Pick(x.ItemNameEn, x.ItemNameAz, language),
                NameEn: x.ItemNameEn,
                NameAz: x.ItemNameAz,
                TotalQuantity: x.TotalQuantity,
                RevenueUsd: x.RevenueUsd,
                RevenueAzn: x.RevenueAzn))
            .ToList();

        return Result<IReadOnlyList<TopDishDto>>.Success(dtos);
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<RatingTrendPointDto>>> GetRatingTrendAsync(
        CancellationToken cancellationToken = default)
    {
        var reviews = await _db.Reviews
            .AsNoTracking()
            .Where(r => r.Status == ReviewStatus.Approved)
            .Select(r => new { r.VisitDate, r.Rating })
            .ToListAsync(cancellationToken);

        IReadOnlyList<RatingTrendPointDto> points = reviews
            .GroupBy(r => new { r.VisitDate.Year, r.VisitDate.Month })
            .OrderBy(g => g.Key.Year)
            .ThenBy(g => g.Key.Month)
            .Select(g => new RatingTrendPointDto(
                YearMonth: string.Create(CultureInfo.InvariantCulture, $"{g.Key.Year:D4}-{g.Key.Month:D2}"),
                AverageRating: Math.Round((decimal)g.Average(x => x.Rating), 1, MidpointRounding.AwayFromZero),
                ReviewCount: g.Count()))
            .ToList();

        return Result<IReadOnlyList<RatingTrendPointDto>>.Success(points);
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<LiveActivityEventDto>>> GetLiveFeedAsync(
        CancellationToken cancellationToken = default)
    {
        List<AuditLog> events = await _db.AuditLogs
            .AsNoTracking()
            .OrderByDescending(a => a.CreatedAtUtc)
            .ThenByDescending(a => a.Id)
            .Take(20)
            .ToListAsync(cancellationToken);

        IReadOnlyList<LiveActivityEventDto> dtos = events
            .Select(e => new LiveActivityEventDto(
                Id: e.Id,
                Action: e.Action,
                EntityName: e.EntityName,
                EntityId: e.EntityId,
                UserName: e.UserName,
                Role: e.Role,
                DetailsJson: e.DetailsJson,
                CreatedAtUtc: e.CreatedAtUtc))
            .ToList();

        return Result<IReadOnlyList<LiveActivityEventDto>>.Success(dtos);
    }
}
