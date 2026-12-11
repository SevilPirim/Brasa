// File: Areas/Admin/Models/OperationsAdminViewModels.cs
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Brasa.Domain.Enums;
using Brasa.Services.Common;
using Brasa.Services.DTOs;

namespace Brasa.Areas.Admin.Models;

// ---------- Reservations Admin ----------

/// <summary>Single slot cell inside the Admin reservations day grid.</summary>
public sealed record ReservationGridCell(
    TimeSpan TimeSlot,
    string FormattedTimeSlot,
    int? ReservationId,
    string? ReservationCode,
    string? GuestName,
    int Guests,
    ReservationStatus? Status);

/// <summary>Single table row inside the Admin reservations day grid.</summary>
public sealed record ReservationGridRow(
    int TableId,
    string TableCode,
    DiningArea Area,
    int Capacity,
    IReadOnlyList<ReservationGridCell> Cells);

/// <summary>Reservation list row for Admin management.</summary>
public sealed record AdminReservationRow(
    int Id,
    string Code,
    DateOnly Date,
    TimeSpan TimeSlot,
    string FormattedTimeSlot,
    int Guests,
    DiningArea Area,
    int? TableId,
    string? TableCode,
    bool IsPrivateDining,
    bool IsCounterTasting,
    string FormattedTastingPrice,
    string GuestName,
    string Contact,
    string? Occasion,
    string? Requests,
    string? StaffNotes,
    ReservationStatus Status,
    DateTime CreatedAtUtc);

/// <summary>Assignable table option for reservation table reassignment.</summary>
public sealed record AdminTableChoice(
    int Id,
    string Code,
    DiningArea Area,
    int Capacity);

/// <summary>Reservations Admin screen model combining filters, day grid, and paginated rows.</summary>
public sealed class AdminReservationsViewModel
{
    /// <summary>Selected calendar date for the day grid.</summary>
    public DateOnly Date { get; init; }

    /// <summary>Optional dining area filter.</summary>
    public DiningArea? Area { get; init; }

    /// <summary>Optional reservation status filter.</summary>
    public ReservationStatus? Status { get; init; }

    /// <summary>Optional code, guest, or contact search term.</summary>
    public string? Search { get; init; }

    /// <summary>Valid time slot columns for the selected day.</summary>
    public IReadOnlyList<string> TimeSlots { get; init; } = Array.Empty<string>();

    /// <summary>Day grid rows per active table.</summary>
    public IReadOnlyList<ReservationGridRow> DayGrid { get; init; } = Array.Empty<ReservationGridRow>();

    /// <summary>Active tables available for reassignment dropdowns.</summary>
    public IReadOnlyList<AdminTableChoice> Tables { get; init; } = Array.Empty<AdminTableChoice>();

    /// <summary>Paginated reservations list matching filters.</summary>
    public PagedResult<AdminReservationRow> Reservations { get; init; } = new();
}

// ---------- Orders Admin ----------

/// <summary>Admin order card / row projection.</summary>
public sealed record AdminOrderRow(
    int Id,
    string OrderNumber,
    OrderType OrderType,
    OrderStatus Status,
    Language Language,
    string CustomerName,
    string CustomerPhone,
    string? DeliveryAddress,
    string FormattedTotal,
    int ItemCount,
    string ItemsSummary,
    OrderStatus? NextStatus,
    DateTime CreatedAtUtc);

/// <summary>Live Kanban board and paginated history view model for Orders Admin.</summary>
public sealed class AdminOrdersViewModel
{
    /// <summary>Optional status filter on history table.</summary>
    public OrderStatus? Status { get; init; }

    /// <summary>Optional order type filter.</summary>
    public OrderType? OrderType { get; init; }

    /// <summary>Optional order number, customer name, or phone search.</summary>
    public string? Search { get; init; }

    /// <summary>Active orders grouped by live progression status.</summary>
    public IReadOnlyDictionary<OrderStatus, IReadOnlyList<AdminOrderRow>> LiveBoard { get; init; } =
        new Dictionary<OrderStatus, IReadOnlyList<AdminOrderRow>>();

    /// <summary>Paginated all-orders ledger.</summary>
    public PagedResult<AdminOrderRow> Orders { get; init; } = new();
}

// ---------- Reviews Admin ----------

/// <summary>Admin review moderation row.</summary>
public sealed record AdminReviewRow(
    int Id,
    string AuthorName,
    int Rating,
    string Comment,
    string? CommentEn,
    string? CommentAz,
    DateOnly VisitDate,
    ReviewStatus Status,
    Language Language,
    bool IsFeatured,
    string? ModerationNote,
    bool IsDeleted,
    DateTime CreatedAtUtc);

/// <summary>Reviews moderation screen model with summary metrics, filters, and pagination.</summary>
public sealed class AdminReviewsViewModel
{
    /// <summary>Status filter.</summary>
    public ReviewStatus? Status { get; init; }

    /// <summary>Search keyword.</summary>
    public string? Search { get; init; }

    /// <summary>Include soft-deleted reviews.</summary>
    public bool ShowDeleted { get; init; }

    /// <summary>Overall approved rating summary.</summary>
    public ReviewSummaryDto Summary { get; init; } = new(0m, 0, Array.Empty<ReviewRatingBucketDto>());

    /// <summary>Pending count across non-deleted reviews.</summary>
    public int PendingCount { get; init; }

    /// <summary>Paginated review rows.</summary>
    public PagedResult<AdminReviewRow> Reviews { get; init; } = new();
}

// ---------- Contact Inbox Admin ----------

/// <summary>Admin contact inbox row with derived mailto/tel reply hint.</summary>
public sealed record AdminContactMessageRow(
    int Id,
    string Name,
    string Contact,
    string Subject,
    string Message,
    bool IsRead,
    DateTime? ReadAtUtc,
    Language Language,
    DateTime CreatedAtUtc,
    string? MailtoHref);

/// <summary>Contact inbox view model.</summary>
public sealed class AdminContactInboxViewModel
{
    /// <summary>Filter: null = all, true = unread only, false = read only.</summary>
    public bool? UnreadOnly { get; init; }

    /// <summary>Search keyword.</summary>
    public string? Search { get; init; }

    /// <summary>Total unread messages count.</summary>
    public int UnreadCount { get; init; }

    /// <summary>Paginated message rows.</summary>
    public PagedResult<AdminContactMessageRow> Messages { get; init; } = new();
}

// ---------- Newsletter & Gift Cards Admin ----------

/// <summary>Admin newsletter subscriber row.</summary>
public sealed record AdminNewsletterRow(
    int Id,
    string Email,
    Language Language,
    bool HasFirstVisitFreeDessert,
    bool FreeDessertRedeemed,
    string? FreeDessertCode,
    bool IsActive,
    DateTime SubscribedAtUtc);

/// <summary>Newsletter management view model.</summary>
public sealed class AdminNewsletterViewModel
{
    /// <summary>Search email or voucher code.</summary>
    public string? Search { get; init; }

    /// <summary>Optional language filter.</summary>
    public Language? Language { get; init; }

    /// <summary>Total active subscribers.</summary>
    public int ActiveCount { get; init; }

    /// <summary>Paginated subscribers.</summary>
    public PagedResult<AdminNewsletterRow> Subscribers { get; init; } = new();
}

/// <summary>Admin digital gift card row.</summary>
public sealed record AdminGiftCardRow(
    int Id,
    string Code,
    string? OrderNumber,
    decimal InitialAmountUsd,
    decimal InitialAmountAzn,
    decimal RemainingBalanceUsd,
    decimal RemainingBalanceAzn,
    GiftCardStatus Status,
    string? RecipientName,
    string? RecipientEmail,
    string? SenderName,
    DateTime? RedeemedAtUtc,
    DateTime? ExpiresAtUtc,
    DateTime CreatedAtUtc);

/// <summary>Gift cards management view model.</summary>
public sealed class AdminGiftCardsViewModel
{
    /// <summary>Optional status filter.</summary>
    public GiftCardStatus? Status { get; init; }

    /// <summary>Optional code, recipient, or order number search.</summary>
    public string? Search { get; init; }

    /// <summary>Paginated gift cards.</summary>
    public PagedResult<AdminGiftCardRow> GiftCards { get; init; } = new();
}

// ---------- Settings & RestaurantInfo Admin ----------

/// <summary>Editable row for a single <see cref="Domain.Entities.AppSetting"/>.</summary>
public sealed class AdminAppSettingItemModel
{
    /// <summary>Primary key.</summary>
    public int Id { get; set; }

    /// <summary>Unique setting key.</summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>Declared type ("decimal", "int", "bool", "string").</summary>
    public string ValueType { get; set; } = "string";

    /// <summary>Editable setting value.</summary>
    [Required(ErrorMessage = "Setting value is required.")]
    [MaxLength(500, ErrorMessage = "Value cannot exceed 500 characters.")]
    public string Value { get; set; } = string.Empty;

    /// <summary>English description.</summary>
    public string? DescriptionEn { get; set; }

    /// <summary>Azerbaijani description.</summary>
    public string? DescriptionAz { get; set; }
}

/// <summary>Settings editor page model.</summary>
public sealed class AdminAppSettingsViewModel
{
    /// <summary>All configurable settings ordered by key.</summary>
    public List<AdminAppSettingItemModel> Settings { get; set; } = new();
}

/// <summary>Bilingual editor model for <see cref="Domain.Entities.RestaurantInfo"/>.</summary>
public sealed class AdminRestaurantInfoEditViewModel
{
    /// <summary>Entity ID.</summary>
    public int Id { get; set; }

    /// <summary>Restaurant brand title.</summary>
    [Required(ErrorMessage = "Brand name is required.")]
    [MaxLength(100)]
    public string BrandName { get; set; } = "BRASA";

    /// <summary>Venue address text (EN).</summary>
    [Required(ErrorMessage = "English address is required.")]
    [MaxLength(240)]
    public string AddressEn { get; set; } = string.Empty;

    /// <summary>Venue address text (AZ).</summary>
    [Required(ErrorMessage = "Azerbaijani address is required.")]
    [MaxLength(240)]
    public string AddressAz { get; set; } = string.Empty;

    /// <summary>Public phone string.</summary>
    [Required(ErrorMessage = "Phone is required.")]
    [MaxLength(40)]
    public string Phone { get; set; } = string.Empty;

    /// <summary>Public email address.</summary>
    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Invalid email format.")]
    [MaxLength(160)]
    public string Email { get; set; } = string.Empty;

    /// <summary>Working hours text (EN).</summary>
    [Required(ErrorMessage = "English working hours text is required.")]
    [MaxLength(240)]
    public string WorkingHoursEn { get; set; } = string.Empty;

    /// <summary>Working hours text (AZ).</summary>
    [Required(ErrorMessage = "Azerbaijani working hours text is required.")]
    [MaxLength(240)]
    public string WorkingHoursAz { get; set; } = string.Empty;

    /// <summary>Daily opening time.</summary>
    public TimeSpan OpeningTime { get; set; }

    /// <summary>Kitchen closing time.</summary>
    public TimeSpan KitchenClosingTime { get; set; }

    /// <summary>Daily venue closing time.</summary>
    public TimeSpan ClosingTime { get; set; }

    /// <summary>Map latitude.</summary>
    [Range(-90.0, 90.0, ErrorMessage = "Latitude must be between -90 and 90.")]
    public decimal Latitude { get; set; }

    /// <summary>Map longitude.</summary>
    [Range(-180.0, 180.0, ErrorMessage = "Longitude must be between -180 and 180.")]
    public decimal Longitude { get; set; }

    /// <summary>Map zoom level.</summary>
    [Range(1, 20, ErrorMessage = "Map zoom must be between 1 and 20.")]
    public int MapZoom { get; set; } = 15;

    /// <summary>Optional Instagram URL.</summary>
    [MaxLength(300)]
    public string? InstagramUrl { get; set; }

    /// <summary>Optional tagline (EN).</summary>
    [MaxLength(300)]
    public string? TaglineEn { get; set; }

    /// <summary>Optional tagline (AZ).</summary>
    [MaxLength(300)]
    public string? TaglineAz { get; set; }
}
