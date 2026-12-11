// File: Services/Implementations/SuperAdminStatsService.cs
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
/// Computes lifetime platform KPI totals and UTF-8 BOM CSV exports for SuperAdmin reporting.
/// </summary>
public sealed class SuperAdminStatsService : ISuperAdminStatsService
{
    private static readonly OrderStatus[] OpenStatuses =
    {
        OrderStatus.Received,
        OrderStatus.OnTheFire,
        OrderStatus.OnTheWay,
        OrderStatus.Packed
    };

    private readonly BrasaDbContext _db;
    private readonly IAuditService _auditService;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new <see cref="SuperAdminStatsService"/>.
    /// </summary>
    public SuperAdminStatsService(
        BrasaDbContext db,
        IAuditService auditService,
        TimeProvider timeProvider)
    {
        _db = db;
        _auditService = auditService;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task<Result<SuperAdminGlobalStatsDto>> GetOverviewAsync(
        CancellationToken cancellationToken = default)
    {
        SuperAdminGlobalStatsDto dto = await ComputeOverviewAsync(cancellationToken);
        return Result<SuperAdminGlobalStatsDto>.Success(dto);
    }

    /// <inheritdoc />
    public async Task<byte[]> ExportCsvAsync(CancellationToken cancellationToken = default)
    {
        SuperAdminGlobalStatsDto stats = await ComputeOverviewAsync(cancellationToken);

        string[] headers = { "Metric", "Value" };
        var rows = new List<string?[]>
        {
            new[] { "GeneratedAtUtc", stats.GeneratedAtUtc.ToString("O", CultureInfo.InvariantCulture) },
            new[] { "LifetimeRevenueUsd", stats.LifetimeRevenueUsd.ToString("F2", CultureInfo.InvariantCulture) },
            new[] { "LifetimeRevenueAzn", stats.LifetimeRevenueAzn.ToString("F2", CultureInfo.InvariantCulture) },
            new[] { "TotalOrders", stats.TotalOrders.ToString(CultureInfo.InvariantCulture) },
            new[] { "ActiveOpenOrders", stats.ActiveOpenOrders.ToString(CultureInfo.InvariantCulture) },
            new[] { "CancelledOrders", stats.CancelledOrders.ToString(CultureInfo.InvariantCulture) },
            new[] { "TotalReservations", stats.TotalReservations.ToString(CultureInfo.InvariantCulture) },
            new[] { "CancelledReservations", stats.CancelledReservations.ToString(CultureInfo.InvariantCulture) },
            new[] { "TotalCustomers", stats.TotalCustomers.ToString(CultureInfo.InvariantCulture) },
            new[] { "ActiveCustomers", stats.ActiveCustomers.ToString(CultureInfo.InvariantCulture) },
            new[] { "TotalAdmins", stats.TotalAdmins.ToString(CultureInfo.InvariantCulture) },
            new[] { "ApprovedReviewsCount", stats.ApprovedReviewsCount.ToString(CultureInfo.InvariantCulture) },
            new[] { "AverageApprovedRating", stats.AverageApprovedRating.ToString("F2", CultureInfo.InvariantCulture) },
            new[] { "ActiveGiftCardsCount", stats.ActiveGiftCardsCount.ToString(CultureInfo.InvariantCulture) },
            new[] { "NewsletterSubscribersCount", stats.NewsletterSubscribersCount.ToString(CultureInfo.InvariantCulture) }
        };

        await _auditService.LogAsync(
            "SuperAdminStatsExported",
            "GlobalStats",
            null,
            new { format = "csv", stats.TotalOrders, stats.LifetimeRevenueUsd, stats.LifetimeRevenueAzn },
            saveChanges: true,
            cancellationToken);

        return CsvExportHelper.BuildUtf8BomCsv(headers, rows);
    }

    private async Task<SuperAdminGlobalStatsDto> ComputeOverviewAsync(CancellationToken cancellationToken)
    {
        DateTime utcNow = _timeProvider.GetUtcNow().UtcDateTime;

        var orderAgg = await _db.Orders
            .AsNoTracking()
            .Select(o => new { o.Status, o.TotalUsd, o.TotalAzn })
            .ToListAsync(cancellationToken);

        int totalOrders = orderAgg.Count;
        int cancelledOrders = orderAgg.Count(o => o.Status == OrderStatus.Cancelled);
        int activeOpenOrders = orderAgg.Count(o => OpenStatuses.Contains(o.Status));
        decimal lifetimeUsd = orderAgg.Where(o => o.Status != OrderStatus.Cancelled).Sum(o => o.TotalUsd);
        decimal lifetimeAzn = orderAgg.Where(o => o.Status != OrderStatus.Cancelled).Sum(o => o.TotalAzn);

        int totalReservations = await _db.Reservations
            .AsNoTracking()
            .CountAsync(cancellationToken);

        int cancelledReservations = await _db.Reservations
            .AsNoTracking()
            .CountAsync(r => r.Status == ReservationStatus.Cancelled, cancellationToken);

        var customerUsers = await (
            from ur in _db.UserRoles.AsNoTracking()
            join r in _db.Roles.AsNoTracking() on ur.RoleId equals r.Id
            join u in _db.Users.AsNoTracking() on ur.UserId equals u.Id
            where r.Name == UserRoleNames.Customer
            select new { u.Id, u.IsActive })
            .Distinct()
            .ToListAsync(cancellationToken);

        int totalCustomers = customerUsers.Count;
        int activeCustomers = customerUsers.Count(c => c.IsActive);

        int totalAdmins = await (
            from ur in _db.UserRoles.AsNoTracking()
            join r in _db.Roles.AsNoTracking() on ur.RoleId equals r.Id
            where r.Name == UserRoleNames.Admin || r.Name == UserRoleNames.SuperAdmin
            select ur.UserId)
            .Distinct()
            .CountAsync(cancellationToken);

        List<int> approvedRatings = await _db.Reviews
            .AsNoTracking()
            .Where(r => r.Status == ReviewStatus.Approved)
            .Select(r => r.Rating)
            .ToListAsync(cancellationToken);

        int approvedReviewsCount = approvedRatings.Count;
        decimal averageRating = approvedReviewsCount > 0
            ? decimal.Round((decimal)approvedRatings.Average(), 2, MidpointRounding.AwayFromZero)
            : 0m;

        int activeGiftCardsCount = await _db.GiftCards
            .AsNoTracking()
            .CountAsync(g => g.Status == GiftCardStatus.Active, cancellationToken);

        int newsletterSubscribersCount = await _db.NewsletterSubscribers
            .AsNoTracking()
            .CountAsync(s => s.IsActive, cancellationToken);

        return new SuperAdminGlobalStatsDto(
            utcNow,
            lifetimeUsd,
            lifetimeAzn,
            totalOrders,
            activeOpenOrders,
            cancelledOrders,
            totalReservations,
            cancelledReservations,
            totalCustomers,
            activeCustomers,
            totalAdmins,
            approvedReviewsCount,
            averageRating,
            activeGiftCardsCount,
            newsletterSubscribersCount);
    }
}
