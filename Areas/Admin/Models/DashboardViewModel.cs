// File: Areas/Admin/Models/DashboardViewModel.cs
using System;
using System.Collections.Generic;
using Brasa.Domain.Enums;

namespace Brasa.Areas.Admin.Models;

/// <summary>
/// Aggregated KPIs and live operational queues for the Admin dashboard.
/// </summary>
public sealed class DashboardViewModel
{
    /// <summary>Local calendar date used for today's reservation metrics.</summary>
    public DateOnly TodayDate { get; init; }

    /// <summary>Total non-cancelled reservations scheduled for today.</summary>
    public int TodayReservationsCount { get; init; }

    /// <summary>Total guests expected across today's active reservations.</summary>
    public int TodayGuestsCount { get; init; }

    /// <summary>Total orders currently in active fulfillment states.</summary>
    public int OpenOrdersCount { get; init; }

    /// <summary>Total guest reviews awaiting moderation.</summary>
    public int PendingReviewsCount { get; init; }

    /// <summary>Total unread contact messages in the inbox.</summary>
    public int UnreadMessagesCount { get; init; }

    /// <summary>Count of active available menu items.</summary>
    public int ActiveMenuItemsCount { get; init; }

    /// <summary>Count of active physical tables.</summary>
    public int ActiveTablesCount { get; init; }

    /// <summary>Count of active newsletter subscribers.</summary>
    public int SubscribersCount { get; init; }

    /// <summary>Today's reservations ordered by time slot.</summary>
    public IReadOnlyList<DashboardReservationItem> TodayReservations { get; init; } = Array.Empty<DashboardReservationItem>();

    /// <summary>Open orders ordered newest first.</summary>
    public IReadOnlyList<DashboardOrderItem> OpenOrders { get; init; } = Array.Empty<DashboardOrderItem>();

    /// <summary>Reviews pending moderation.</summary>
    public IReadOnlyList<DashboardReviewItem> PendingReviews { get; init; } = Array.Empty<DashboardReviewItem>();

    /// <summary>Unread contact messages ordered newest first.</summary>
    public IReadOnlyList<DashboardMessageItem> UnreadMessages { get; init; } = Array.Empty<DashboardMessageItem>();
}

/// <summary>Dashboard reservation summary row.</summary>
public sealed record DashboardReservationItem(
    int Id,
    string Code,
    string FormattedTimeSlot,
    int Guests,
    DiningArea Area,
    string? TableCode,
    string GuestName,
    string Contact,
    bool IsPrivateDining,
    bool IsCounterTasting,
    ReservationStatus Status);

/// <summary>Dashboard open order summary row.</summary>
public sealed record DashboardOrderItem(
    int Id,
    string OrderNumber,
    OrderType OrderType,
    OrderStatus Status,
    Language Language,
    string CustomerName,
    string FormattedTotal,
    int ItemCount,
    DateTime CreatedAtUtc);

/// <summary>Dashboard pending review summary row.</summary>
public sealed record DashboardReviewItem(
    int Id,
    string AuthorName,
    int Rating,
    string Comment,
    DateOnly VisitDate,
    Language Language,
    DateTime CreatedAtUtc);

/// <summary>Dashboard unread contact message summary row.</summary>
public sealed record DashboardMessageItem(
    int Id,
    string Name,
    string Contact,
    string Subject,
    string MessagePreview,
    DateTime CreatedAtUtc);
