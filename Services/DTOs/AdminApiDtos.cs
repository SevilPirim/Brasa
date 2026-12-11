// File: Services/DTOs/AdminApiDtos.cs
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Brasa.Domain.Enums;
using Brasa.Services.Common;

namespace Brasa.Services.DTOs;

// ---------- Dashboard ----------

/// <summary>
/// Real-time operational KPI summary returned by <c>GET /api/admin/dashboard/summary</c>.
/// </summary>
public sealed record AdminDashboardSummaryDto(
    int TodayReservationsCount,
    int Upcoming7DaysCount,
    int CancelledTodayCount,
    IReadOnlyDictionary<OrderStatus, int> OpenOrdersByStatus,
    decimal TodayRevenueUsd,
    decimal TodayRevenueAzn,
    int PendingReviewsCount,
    int PendingRepliesCount,
    int UnreadMessagesCount,
    int NewSubscribersThisWeekCount);

/// <summary>
/// Single calendar day bucket in reservation lifecycle trend reports.
/// </summary>
public sealed record ReservationTrendPointDto(
    DateOnly Date,
    int Created,
    int Cancelled,
    int Completed,
    int NoShow);

/// <summary>
/// Single calendar day bucket in daily revenue reports.
/// </summary>
public sealed record RevenueTrendPointDto(
    DateOnly Date,
    int OrderCount,
    decimal RevenueUsd,
    decimal RevenueAzn);

/// <summary>
/// Top-selling dish performance row.
/// </summary>
public sealed record TopDishDto(
    int MenuItemId,
    string Name,
    string NameEn,
    string NameAz,
    int TotalQuantity,
    decimal RevenueUsd,
    decimal RevenueAzn);

/// <summary>
/// Monthly approved guest rating aggregate.
/// </summary>
public sealed record RatingTrendPointDto(
    string YearMonth,
    decimal AverageRating,
    int ReviewCount);

/// <summary>
/// Live activity event item sourced from <c>AuditLogs</c>.
/// </summary>
public sealed record LiveActivityEventDto(
    int Id,
    string Action,
    string EntityName,
    string? EntityId,
    string UserName,
    string Role,
    string DetailsJson,
    DateTime CreatedAtUtc);

// ---------- Admin Reservations ----------

/// <summary>
/// Filter and pagination parameters for <c>GET /api/admin/reservations</c>.
/// </summary>
public sealed class AdminReservationFilterQuery
{
    /// <summary>Optional start date filter (inclusive).</summary>
    public DateOnly? DateFrom { get; set; }

    /// <summary>Optional end date filter (inclusive).</summary>
    public DateOnly? DateTo { get; set; }

    /// <summary>Optional booking status filter.</summary>
    public ReservationStatus? Status { get; set; }

    /// <summary>Optional dining area filter.</summary>
    public DiningArea? Area { get; set; }

    /// <summary>Optional reservation code filter (partial match).</summary>
    public string? Code { get; set; }

    /// <summary>Optional guest name or contact filter.</summary>
    public string? Guest { get; set; }

    /// <summary>Optional private dining flag filter (9+ guests).</summary>
    public bool? PrivateDining { get; set; }

    /// <summary>Sort field (<c>date</c>, <c>createdAt</c>, <c>guests</c>, <c>status</c>).</summary>
    public string? SortBy { get; set; }

    /// <summary>Sort direction (<c>asc</c> or <c>desc</c>).</summary>
    public string? SortDir { get; set; }

    /// <summary>1-based page number.</summary>
    public int Page { get; set; } = 1;

    /// <summary>Page size (1..100).</summary>
    public int PageSize { get; set; } = 20;
}

/// <summary>
/// Complete admin reservation record projection.
/// </summary>
public sealed record AdminApiReservationDto(
    int Id,
    string Code,
    DateOnly Date,
    TimeSpan TimeSlot,
    string FormattedTimeSlot,
    int Guests,
    DiningArea Area,
    int? TableId,
    string? TableCode,
    string? TableName,
    bool IsPrivateDining,
    bool IsCounterTasting,
    decimal TastingPriceUsd,
    decimal TastingPriceAzn,
    string GuestName,
    string Contact,
    int? CustomerUserId,
    string? Occasion,
    string? Requests,
    string? StaffNotes,
    ReservationStatus Status,
    Language Language,
    DateTime CreatedAtUtc,
    DateTime? CancelledAtUtc,
    string? CancelReason);

/// <summary>
/// Request payload for <c>PUT /api/admin/reservations/{id}/status</c>.
/// </summary>
public sealed class UpdateAdminReservationStatusRequest
{
    /// <summary>Target reservation status.</summary>
    /// <example>Completed</example>
    public ReservationStatus Status { get; set; }

    /// <summary>Optional note or cancellation reason recorded when transitioning status.</summary>
    /// <example>Guest seated on arrival.</example>
    [MaxLength(400)]
    public string? Reason { get; set; }
}

/// <summary>
/// Request payload for <c>PUT /api/admin/reservations/{id}/table</c>.
/// </summary>
public sealed class ReassignReservationTableRequest
{
    /// <summary>Target floor-plan table ID, or null to unassign.</summary>
    /// <example>7</example>
    public int? TableId { get; set; }

    /// <summary>Optional updated staff coordination notes.</summary>
    /// <example>Moved to corner booth per VIP note.</example>
    [MaxLength(400)]
    public string? StaffNotes { get; set; }
}

/// <summary>
/// Shared cancellation reason request for admin reservation and order cancellation.
/// </summary>
public sealed class AdminCancelReasonRequest
{
    /// <summary>Reason recorded by staff during cancellation.</summary>
    /// <example>Requested reschedule by phone.</example>
    [MaxLength(400)]
    public string? Reason { get; set; }
}

/// <summary>
/// Staff-created reservation payload (<c>POST /api/admin/reservations</c>).
/// </summary>
public sealed class AdminCreateReservationRequest
{
    /// <summary>Calendar date within allowed booking horizon.</summary>
    /// <example>2026-12-12</example>
    public DateOnly Date { get; set; }

    /// <summary>Valid reservation slot time.</summary>
    /// <example>19:30</example>
    public TimeSpan TimeSlot { get; set; }

    /// <summary>Number of guests (1..12).</summary>
    /// <example>4</example>
    public int Guests { get; set; } = 2;

    /// <summary>Preferred dining area.</summary>
    /// <example>MainHall</example>
    public DiningArea Area { get; set; } = DiningArea.MainHall;

    /// <summary>Optional specific floor-plan table ID.</summary>
    public int? TableId { get; set; }

    /// <summary>Set true for Chef's Counter tasting experience.</summary>
    public bool IsCounterTasting { get; set; }

    /// <summary>Optional customer user ID when linking to an existing customer account.</summary>
    public int? CustomerUserId { get; set; }

    /// <summary>Guest full name.</summary>
    /// <example>Kamran Mammadov</example>
    [Required]
    [MaxLength(120)]
    public string GuestName { get; set; } = string.Empty;

    /// <summary>Guest phone number or email.</summary>
    /// <example>+994507778899</example>
    [Required]
    [MaxLength(160)]
    public string Contact { get; set; } = string.Empty;

    /// <summary>Optional occasion.</summary>
    [MaxLength(120)]
    public string? Occasion { get; set; }

    /// <summary>Optional guest requests.</summary>
    [MaxLength(600)]
    public string? Requests { get; set; }

    /// <summary>Optional internal staff note.</summary>
    [MaxLength(400)]
    public string? StaffNotes { get; set; }
}

// ---------- Admin Orders ----------

/// <summary>
/// Live kitchen board grouped by status alongside paginated full order ledger.
/// </summary>
public sealed record AdminOrdersBoardApiResponse(
    IReadOnlyDictionary<OrderStatus, IReadOnlyList<OrderDto>> BoardByStatus,
    PagedResult<OrderDto> Orders);

/// <summary>
/// Printable kitchen/thermal ticket JSON payload for <c>GET /api/admin/orders/{id}/ticket</c>.
/// </summary>
public sealed record AdminOrderTicketLineDto(
    int Quantity,
    string NameEn,
    string NameAz,
    bool IsGiftCard,
    IReadOnlyList<string> OptionsEn,
    IReadOnlyList<string> OptionsAz,
    string? SpecialInstructions,
    decimal LineTotalUsd,
    decimal LineTotalAzn);

/// <summary>
/// Complete printable kitchen/POS ticket projection.
/// </summary>
public sealed record AdminOrderTicketDto(
    int OrderId,
    string OrderNumber,
    OrderType OrderType,
    OrderStatus Status,
    Language Language,
    string BrandName,
    DateTime PrintedAtUtc,
    DateTime CreatedAtUtc,
    int EstimatedMinutes,
    string CustomerName,
    string CustomerPhone,
    string? DeliveryAddress,
    string? DeliveryNotes,
    IReadOnlyList<AdminOrderTicketLineDto> Items,
    decimal SubtotalUsd,
    decimal SubtotalAzn,
    decimal DeliveryFeeUsd,
    decimal DeliveryFeeAzn,
    decimal TipUsd,
    decimal TipAzn,
    decimal TotalUsd,
    decimal TotalAzn,
    string FormattedTotal);

// ---------- Admin Reviews & Replies Moderation ----------

/// <summary>
/// Detailed review projection for admin moderation queues.
/// </summary>
public sealed record AdminApiReviewDto(
    int Id,
    string AuthorName,
    int? CustomerUserId,
    int Rating,
    string Comment,
    string? CommentEn,
    string? CommentAz,
    DateOnly VisitDate,
    ReviewStatus Status,
    Language Language,
    bool IsFeatured,
    string? ModerationNote,
    string? AdminNote,
    bool IsDeleted,
    DateTime CreatedAtUtc,
    DateTime? EditedAtUtc,
    IReadOnlyList<ReviewReplyDto> Replies);

/// <summary>
/// Detailed reply projection for pending moderation queue (<c>GET /api/admin/reviews/replies/pending</c>).
/// </summary>
public sealed record AdminApiReviewReplyDto(
    int Id,
    int ReviewId,
    string ReviewAuthorName,
    string ReviewExcerpt,
    int AuthorUserId,
    string AuthorName,
    string AuthorRole,
    bool IsOfficial,
    string Body,
    ReviewStatus Status,
    DateTime CreatedAtUtc);

/// <summary>
/// Optional moderation note payload used when rejecting reviews.
/// </summary>
public sealed class ReviewModerationNoteRequest
{
    /// <summary>Optional internal or guest-visible moderation note.</summary>
    /// <example>Contains unverified promotional link.</example>
    [MaxLength(400)]
    public string? Note { get; set; }
}

/// <summary>
/// Payload for <c>PUT /api/admin/reviews/{id}/note</c>.
/// </summary>
public sealed class UpdateReviewAdminNoteRequest
{
    /// <summary>Administrator note stored on the review.</summary>
    /// <example>Verified guest dining receipt BR-904210.</example>
    [MaxLength(400)]
    public string? AdminNote { get; set; }
}

/// <summary>
/// Bulk review moderation request (<c>POST /api/admin/reviews/bulk</c>).
/// </summary>
public sealed class BulkReviewModerationRequest
{
    /// <summary>Target review IDs.</summary>
    /// <example>[11, 12]</example>
    public IReadOnlyList<int> Ids { get; set; } = Array.Empty<int>();

    /// <summary>Bulk action: <c>Approve</c>, <c>Reject</c>, or <c>Delete</c>.</summary>
    /// <example>Approve</example>
    [Required]
    public string Action { get; set; } = "Approve";

    /// <summary>Optional moderation note applied to rejected reviews.</summary>
    [MaxLength(400)]
    public string? Note { get; set; }
}

// ---------- Contact & Newsletter ----------

/// <summary>
/// Admin contact message projection.
/// </summary>
public sealed record AdminApiContactMessageDto(
    int Id,
    string Name,
    string Contact,
    string Subject,
    string Message,
    Language Language,
    bool IsRead,
    DateTime CreatedAtUtc);

/// <summary>
/// Paginated contact inbox payload including unread counter.
/// </summary>
public sealed record AdminContactInboxApiResponse(
    int UnreadCount,
    PagedResult<AdminApiContactMessageDto> Messages);

/// <summary>
/// Admin newsletter subscriber projection.
/// </summary>
public sealed record AdminApiNewsletterDto(
    int Id,
    string Email,
    Language Language,
    bool HasFirstVisitFreeDessert,
    bool FreeDessertRedeemed,
    string? FreeDessertCode,
    bool IsActive,
    DateTime SubscribedAtUtc);

// ---------- Menu CRUD ----------

/// <summary>
/// Admin menu category projection with dish counts.
/// </summary>
public sealed record AdminApiMenuCategoryDto(
    int Id,
    string Slug,
    string NameEn,
    string NameAz,
    string? DescriptionEn,
    string? DescriptionAz,
    string IconKey,
    int SortOrder,
    bool IsActive,
    int ItemCount);

/// <summary>
/// Request payload to create or update a menu category.
/// </summary>
public sealed class SaveMenuCategoryApiRequest
{
    /// <summary>Unique lowercase category slug.</summary>
    /// <example>smoked-sides</example>
    [Required]
    [MaxLength(60)]
    public string Slug { get; set; } = string.Empty;

    /// <summary>English category title.</summary>
    /// <example>Smoked Sides</example>
    [Required]
    [MaxLength(100)]
    public string NameEn { get; set; } = string.Empty;

    /// <summary>Azerbaijani category title.</summary>
    /// <example>Tüstülü Qarnirlər</example>
    [Required]
    [MaxLength(100)]
    public string NameAz { get; set; } = string.Empty;

    /// <summary>Optional English description.</summary>
    [MaxLength(300)]
    public string? DescriptionEn { get; set; }

    /// <summary>Optional Azerbaijani description.</summary>
    [MaxLength(300)]
    public string? DescriptionAz { get; set; }

    /// <summary>SVG icon identifier.</summary>
    /// <example>flame</example>
    [MaxLength(40)]
    public string IconKey { get; set; } = "flame";

    /// <summary>Ascending sort position.</summary>
    public int SortOrder { get; set; }

    /// <summary>Whether category appears publicly.</summary>
    public bool IsActive { get; set; } = true;
}

/// <summary>
/// Linked customization option specification for menu item create/update.
/// </summary>
public sealed class MenuItemOptionLinkInput
{
    /// <summary>Target option identifier.</summary>
    /// <example>2</example>
    public int MenuItemOptionId { get; set; }

    /// <summary>Marks this option as pre-selected default in its group.</summary>
    public bool IsDefault { get; set; }

    /// <summary>Display ordering index.</summary>
    public int SortOrder { get; set; }
}

/// <summary>
/// Reusable option catalog row for admin dish configuration.
/// </summary>
public sealed record AdminMenuOptionDto(
    int Id,
    string Code,
    string NameEn,
    string NameAz,
    OptionType OptionType,
    OptionApplicability Applicability,
    decimal ExtraPriceUsd,
    decimal ExtraPriceAzn,
    bool IsRequired,
    bool IsAvailable,
    int SortOrder);

/// <summary>
/// Complete admin menu item projection.
/// </summary>
public sealed record AdminApiMenuItemDto(
    int Id,
    int CategoryId,
    string CategoryNameEn,
    string Slug,
    string NameEn,
    string NameAz,
    string DescriptionEn,
    string DescriptionAz,
    string ImageUnsplashId,
    string ImageUrl,
    int PrepMinutes,
    decimal PriceUsd,
    decimal PriceAzn,
    DietTags DietTags,
    OptionApplicability? ApplicableOptionKind,
    bool IsAvailable,
    bool IsFeatured,
    bool IsDeleted,
    int SortOrder,
    IReadOnlyList<MenuItemOptionLinkInput> OptionLinks);

/// <summary>
/// Request payload to create or update a menu dish.
/// </summary>
public sealed class SaveMenuItemApiRequest
{
    /// <summary>Parent category ID.</summary>
    /// <example>2</example>
    public int CategoryId { get; set; }

    /// <summary>Unique dish slug.</summary>
    /// <example>oak-lamb-ribs</example>
    [Required]
    [MaxLength(60)]
    public string Slug { get; set; } = string.Empty;

    /// <summary>English dish name.</summary>
    /// <example>Oak-fired lamb ribs</example>
    [Required]
    [MaxLength(120)]
    public string NameEn { get; set; } = string.Empty;

    /// <summary>Azerbaijani dish name.</summary>
    /// <example>Palıd közündə quzu qabırğası</example>
    [Required]
    [MaxLength(120)]
    public string NameAz { get; set; } = string.Empty;

    /// <summary>English dish description.</summary>
    [Required]
    [MaxLength(600)]
    public string DescriptionEn { get; set; } = string.Empty;

    /// <summary>Azerbaijani dish description.</summary>
    [Required]
    [MaxLength(600)]
    public string DescriptionAz { get; set; } = string.Empty;

    /// <summary>Unsplash photo ID or full image URL (empty falls back to placeholder).</summary>
    /// <example>1544025162-d76694265947</example>
    [MaxLength(300)]
    public string ImageUnsplashId { get; set; } = string.Empty;

    /// <summary>Prep duration in minutes (1..240).</summary>
    /// <example>22</example>
    public int PrepMinutes { get; set; } = 15;

    /// <summary>Price in USD (0.01..10000).</summary>
    /// <example>44.00</example>
    public decimal PriceUsd { get; set; }

    /// <summary>Price in AZN (0.01..20000).</summary>
    /// <example>75.00</example>
    public decimal PriceAzn { get; set; }

    /// <summary>Dietary flags bitmask or comma/enum combination.</summary>
    public DietTags DietTags { get; set; } = DietTags.None;

    /// <summary>Applicable option group (Meat, Pizza, Side, or null).</summary>
    public OptionApplicability? ApplicableOptionKind { get; set; }

    /// <summary>Availability state.</summary>
    public bool IsAvailable { get; set; } = true;

    /// <summary>Homepage featured dish flag.</summary>
    public bool IsFeatured { get; set; }

    /// <summary>Display sort order.</summary>
    public int SortOrder { get; set; }

    /// <summary>Option links assigned to this dish.</summary>
    public IReadOnlyList<MenuItemOptionLinkInput> OptionLinks { get; set; } = Array.Empty<MenuItemOptionLinkInput>();
}

/// <summary>
/// Single entity sort order update item.
/// </summary>
public sealed class ReorderSortItem
{
    /// <summary>Entity ID.</summary>
    public int Id { get; set; }

    /// <summary>New ascending SortOrder value.</summary>
    public int SortOrder { get; set; }
}

/// <summary>
/// Batch reorder payload by explicit ID ordering or explicit SortOrder pairs.
/// </summary>
public sealed class ReorderIdsRequest
{
    /// <summary>Ordered IDs (assigned SortOrder 1..N when <see cref="Items"/> is omitted).</summary>
    public IReadOnlyList<int> Ids { get; set; } = Array.Empty<int>();

    /// <summary>Explicit ID-to-SortOrder assignments.</summary>
    public IReadOnlyList<ReorderSortItem> Items { get; set; } = Array.Empty<ReorderSortItem>();
}

// ---------- About, RestaurantInfo, GiftCards, AppSettings ----------

/// <summary>
/// About CMS statistic item DTO.
/// </summary>
public sealed record AdminAboutStatDto(
    int Id,
    string Value,
    string LabelEn,
    string LabelAz,
    string? UnitEn,
    string? UnitAz,
    int SortOrder);

/// <summary>
/// Full About CMS section projection including ordered statistics.
/// </summary>
public sealed record AdminAboutApiDto(
    int Id,
    string TitleEn,
    string TitleAz,
    string? SubtitleEn,
    string? SubtitleAz,
    string StoryParagraph1En,
    string StoryParagraph1Az,
    string StoryParagraph2En,
    string StoryParagraph2Az,
    string StoryParagraph3En,
    string StoryParagraph3Az,
    string PhilosophyEn,
    string PhilosophyAz,
    string ChefName,
    string ChefRoleEn,
    string ChefRoleAz,
    string ChefQuoteEn,
    string ChefQuoteAz,
    string PrimaryImageUrl,
    string? SecondaryImageUrl,
    string? ChefImageUrl,
    IReadOnlyList<AdminAboutStatDto> Stats);

/// <summary>
/// Request payload to update About CMS narrative, chef highlight, and imagery.
/// </summary>
public sealed class UpdateAboutSectionApiRequest
{
    /// <summary>English section title.</summary>
    [Required] [MaxLength(160)] public string TitleEn { get; set; } = string.Empty;
    /// <summary>Azerbaijani section title.</summary>
    [Required] [MaxLength(160)] public string TitleAz { get; set; } = string.Empty;
    /// <summary>Optional English subtitle.</summary>
    [MaxLength(240)] public string? SubtitleEn { get; set; }
    /// <summary>Optional Azerbaijani subtitle.</summary>
    [MaxLength(240)] public string? SubtitleAz { get; set; }
    /// <summary>Story paragraph 1 (EN).</summary>
    [Required] [MaxLength(1500)] public string StoryParagraph1En { get; set; } = string.Empty;
    /// <summary>Story paragraph 1 (AZ).</summary>
    [Required] [MaxLength(1500)] public string StoryParagraph1Az { get; set; } = string.Empty;
    /// <summary>Story paragraph 2 (EN).</summary>
    [Required] [MaxLength(1500)] public string StoryParagraph2En { get; set; } = string.Empty;
    /// <summary>Story paragraph 2 (AZ).</summary>
    [Required] [MaxLength(1500)] public string StoryParagraph2Az { get; set; } = string.Empty;
    /// <summary>Story paragraph 3 (EN).</summary>
    [Required] [MaxLength(1500)] public string StoryParagraph3En { get; set; } = string.Empty;
    /// <summary>Story paragraph 3 (AZ).</summary>
    [Required] [MaxLength(1500)] public string StoryParagraph3Az { get; set; } = string.Empty;
    /// <summary>Fire philosophy (EN).</summary>
    [Required] [MaxLength(1000)] public string PhilosophyEn { get; set; } = string.Empty;
    /// <summary>Fire philosophy (AZ).</summary>
    [Required] [MaxLength(1000)] public string PhilosophyAz { get; set; } = string.Empty;
    /// <summary>Head chef full name.</summary>
    [Required] [MaxLength(120)] public string ChefName { get; set; } = string.Empty;
    /// <summary>Chef role title (EN).</summary>
    [Required] [MaxLength(120)] public string ChefRoleEn { get; set; } = string.Empty;
    /// <summary>Chef role title (AZ).</summary>
    [Required] [MaxLength(120)] public string ChefRoleAz { get; set; } = string.Empty;
    /// <summary>Chef quote (EN).</summary>
    [Required] [MaxLength(600)] public string ChefQuoteEn { get; set; } = string.Empty;
    /// <summary>Chef quote (AZ).</summary>
    [Required] [MaxLength(600)] public string ChefQuoteAz { get; set; } = string.Empty;
    /// <summary>Primary editorial photograph URL.</summary>
    [Required] [MaxLength(500)] public string PrimaryImageUrl { get; set; } = string.Empty;
    /// <summary>Optional secondary interior photograph URL.</summary>
    [MaxLength(500)] public string? SecondaryImageUrl { get; set; }
    /// <summary>Optional chef portrait photograph URL.</summary>
    [MaxLength(500)] public string? ChefImageUrl { get; set; }
}

/// <summary>
/// Payload to create or update a statistic card under the About section.
/// </summary>
public sealed class SaveAboutStatApiRequest
{
    /// <summary>Display value (e.g. "900°F" or "14,000").</summary>
    [Required] [MaxLength(40)] public string Value { get; set; } = string.Empty;
    /// <summary>English label.</summary>
    [Required] [MaxLength(100)] public string LabelEn { get; set; } = string.Empty;
    /// <summary>Azerbaijani label.</summary>
    [Required] [MaxLength(100)] public string LabelAz { get; set; } = string.Empty;
    /// <summary>Optional English unit.</summary>
    [MaxLength(40)] public string? UnitEn { get; set; }
    /// <summary>Optional Azerbaijani unit.</summary>
    [MaxLength(40)] public string? UnitAz { get; set; }
    /// <summary>Sort order index (0..100).</summary>
    public int SortOrder { get; set; }
}

/// <summary>
/// Bilingual RestaurantInfo DTO and update payload.
/// </summary>
public sealed class RestaurantInfoApiModel
{
    /// <summary>Brand name.</summary>
    [Required] [MaxLength(100)] public string BrandName { get; set; } = "BRASA";
    /// <summary>Venue address (EN).</summary>
    [Required] [MaxLength(240)] public string AddressEn { get; set; } = string.Empty;
    /// <summary>Venue address (AZ).</summary>
    [Required] [MaxLength(240)] public string AddressAz { get; set; } = string.Empty;
    /// <summary>Public contact phone.</summary>
    [Required] [MaxLength(40)] public string Phone { get; set; } = string.Empty;
    /// <summary>Public contact email.</summary>
    [Required] [EmailAddress] [MaxLength(160)] public string Email { get; set; } = string.Empty;
    /// <summary>Working hours text (EN).</summary>
    [Required] [MaxLength(240)] public string WorkingHoursEn { get; set; } = string.Empty;
    /// <summary>Working hours text (AZ).</summary>
    [Required] [MaxLength(240)] public string WorkingHoursAz { get; set; } = string.Empty;
    /// <summary>Daily opening time.</summary>
    public TimeSpan OpeningTime { get; set; }
    /// <summary>Kitchen last-order closing time.</summary>
    public TimeSpan KitchenClosingTime { get; set; }
    /// <summary>Venue closing time.</summary>
    public TimeSpan ClosingTime { get; set; }
    /// <summary>Latitude (-90..90).</summary>
    [Range(-90.0, 90.0)] public decimal Latitude { get; set; }
    /// <summary>Longitude (-180..180).</summary>
    [Range(-180.0, 180.0)] public decimal Longitude { get; set; }
    /// <summary>Map zoom (1..20).</summary>
    [Range(1, 20)] public int MapZoom { get; set; } = 15;
    /// <summary>Optional Instagram URL.</summary>
    [MaxLength(300)] public string? InstagramUrl { get; set; }
    /// <summary>Optional footer tagline (EN).</summary>
    [MaxLength(300)] public string? TaglineEn { get; set; }
    /// <summary>Optional footer tagline (AZ).</summary>
    [MaxLength(300)] public string? TaglineAz { get; set; }
}

/// <summary>
/// Admin gift card ledger row.
/// </summary>
public sealed record AdminApiGiftCardDto(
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

/// <summary>
/// Request payload to update a gift card's status.
/// </summary>
public sealed class UpdateGiftCardStatusRequest
{
    /// <summary>Target gift card status (<c>Active</c>, <c>Redeemed</c>, or <c>Expired</c>).</summary>
    public GiftCardStatus Status { get; set; }
}

/// <summary>
/// Non-critical operational setting DTO.
/// </summary>
public sealed record AdminAppSettingDto(
    int Id,
    string Key,
    string Value,
    string ValueType,
    string DescriptionEn,
    string DescriptionAz);

/// <summary>
/// Key-value setting update entry.
/// </summary>
public sealed class UpdateAppSettingEntry
{
    /// <summary>Setting key (non-critical operational setting only for Admin).</summary>
    /// <example>DeliveryEtaMinutes</example>
    [Required] [MaxLength(80)] public string Key { get; set; } = string.Empty;

    /// <summary>Updated setting value matching the key's declared type.</summary>
    /// <example>45</example>
    [Required] [MaxLength(400)] public string Value { get; set; } = string.Empty;
}

/// <summary>
/// Batch update request for non-critical operational settings.
/// </summary>
public sealed class UpdateAdminSettingsRequest
{
    /// <summary>List of operational setting updates.</summary>
    public IReadOnlyList<UpdateAppSettingEntry> Settings { get; set; } = Array.Empty<UpdateAppSettingEntry>();
}
