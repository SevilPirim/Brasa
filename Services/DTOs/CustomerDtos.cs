// File: Services/DTOs/CustomerDtos.cs
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Brasa.Domain.Enums;

namespace Brasa.Services.DTOs;

/// <summary>
/// Saved customer delivery address projection.
/// </summary>
public sealed record CustomerAddressDto(
    int Id,
    string Label,
    string Line1,
    string? Line2,
    string? Instructions,
    decimal? Latitude,
    decimal? Longitude,
    bool IsDefault);

/// <summary>
/// Complete customer profile and saved addresses response for <c>/api/me/profile</c>.
/// </summary>
public sealed record CustomerProfileDto(
    int UserId,
    string Email,
    string FullName,
    Language Language,
    string? AvatarUrl,
    string? Phone,
    bool MarketingOptIn,
    string? Notes,
    IReadOnlyList<CustomerAddressDto> Addresses);

/// <summary>
/// Payload to update customer profile details (<c>PUT /api/me/profile</c>).
/// </summary>
public sealed class UpdateCustomerProfileRequest
{
    /// <summary>Updated full name.</summary>
    /// <example>Aysel Hasanova</example>
    [Required(ErrorMessage = "Full name is required.")]
    [MaxLength(120, ErrorMessage = "Full name cannot exceed 120 characters.")]
    public string FullName { get; set; } = string.Empty;

    /// <summary>Contact phone number.</summary>
    /// <example>+994501112233</example>
    [MaxLength(32, ErrorMessage = "Phone cannot exceed 32 characters.")]
    public string? Phone { get; set; }

    /// <summary>Preferred interface language.</summary>
    /// <example>En</example>
    public Language Language { get; set; } = Language.En;

    /// <summary>Whether the guest consents to seasonal marketing emails.</summary>
    /// <example>true</example>
    public bool MarketingOptIn { get; set; }

    /// <summary>Optional dietary or seating notes.</summary>
    /// <example>Window booth preferred.</example>
    [MaxLength(500, ErrorMessage = "Notes cannot exceed 500 characters.")]
    public string? Notes { get; set; }
}

/// <summary>
/// Payload to update the authenticated customer's avatar URL (<c>PUT /api/me/profile/avatar</c>).
/// </summary>
public sealed class UpdateAvatarRequest
{
    /// <summary>HTTPS image URL for profile avatar, or null/empty to clear.</summary>
    /// <example>https://images.unsplash.com/photo-1544005313-94ddf0286df2?w=300</example>
    [MaxLength(500, ErrorMessage = "Avatar URL cannot exceed 500 characters.")]
    public string? AvatarUrl { get; set; }
}

/// <summary>
/// Request payload to create or update a saved customer delivery address.
/// </summary>
public sealed class SaveCustomerAddressRequest
{
    /// <summary>Short label such as Home or Office.</summary>
    /// <example>Office</example>
    [Required(ErrorMessage = "Address label is required.")]
    [MaxLength(60, ErrorMessage = "Label cannot exceed 60 characters.")]
    public string Label { get; set; } = string.Empty;

    /// <summary>Primary street address line.</summary>
    /// <example>18 Hearth Boulevard, Floor 5</example>
    [Required(ErrorMessage = "Address line 1 is required.")]
    [MaxLength(200, ErrorMessage = "Line1 cannot exceed 200 characters.")]
    public string Line1 { get; set; } = string.Empty;

    /// <summary>Optional apartment, suite, or entrance line.</summary>
    /// <example>Suite 502</example>
    [MaxLength(200, ErrorMessage = "Line2 cannot exceed 200 characters.")]
    public string? Line2 { get; set; }

    /// <summary>Optional delivery courier instructions.</summary>
    /// <example>Leave with reception security.</example>
    [MaxLength(300, ErrorMessage = "Instructions cannot exceed 300 characters.")]
    public string? Instructions { get; set; }

    /// <summary>Optional latitude coordinate (-90..90).</summary>
    /// <example>40.3777</example>
    [Range(-90.0, 90.0, ErrorMessage = "Latitude must be between -90 and 90.")]
    public decimal? Latitude { get; set; }

    /// <summary>Optional longitude coordinate (-180..180).</summary>
    /// <example>49.8920</example>
    [Range(-180.0, 180.0, ErrorMessage = "Longitude must be between -180 and 180.")]
    public decimal? Longitude { get; set; }

    /// <summary>Sets this address as the customer's sole default delivery destination.</summary>
    /// <example>true</example>
    public bool IsDefault { get; set; }
}

/// <summary>
/// Authenticated customer reservation booking request (defaults guest name/contact from profile when omitted).
/// </summary>
public sealed class CreateMyReservationRequest
{
    /// <summary>Target reservation calendar date.</summary>
    /// <example>2026-12-10</example>
    [Required(ErrorMessage = "Date is required.")]
    public DateOnly Date { get; set; }

    /// <summary>Reservation start time slot (HH:mm or HH:mm:ss).</summary>
    /// <example>19:30</example>
    [Required(ErrorMessage = "Time slot is required.")]
    public TimeSpan TimeSlot { get; set; }

    /// <summary>Number of guests (1 to 12; 9+ triggers private dining rules).</summary>
    /// <example>2</example>
    [Range(1, 12, ErrorMessage = "Guest count must be between 1 and 12.")]
    public int Guests { get; set; } = 2;

    /// <summary>Dining area (Counter, MainHall, or Terrace).</summary>
    /// <example>MainHall</example>
    public DiningArea Area { get; set; } = DiningArea.MainHall;

    /// <summary>Optional explicitly chosen floor-plan table ID.</summary>
    public int? TableId { get; set; }

    /// <summary>True when booking the chef's counter 7-course tasting experience.</summary>
    /// <example>false</example>
    public bool IsCounterTasting { get; set; }

    /// <summary>Optional guest name override (defaults to authenticated user's FullName).</summary>
    [MaxLength(120, ErrorMessage = "Guest name cannot exceed 120 characters.")]
    public string? GuestName { get; set; }

    /// <summary>Optional phone or email contact override (defaults to profile phone or account email).</summary>
    [MaxLength(160, ErrorMessage = "Contact cannot exceed 160 characters.")]
    public string? Contact { get; set; }

    /// <summary>Optional special occasion note.</summary>
    /// <example>Birthday celebration</example>
    [MaxLength(120, ErrorMessage = "Occasion cannot exceed 120 characters.")]
    public string? Occasion { get; set; }

    /// <summary>Optional seating or dietary requests.</summary>
    /// <example>Quiet corner table</example>
    [MaxLength(600, ErrorMessage = "Requests cannot exceed 600 characters.")]
    public string? Requests { get; set; }
}

/// <summary>
/// Payload to cancel a customer's own reservation within allowed notice hours.
/// </summary>
public sealed class CancelMyReservationRequest
{
    /// <summary>Reason for cancellation.</summary>
    /// <example>Travel plans delayed until next week.</example>
    [MaxLength(400, ErrorMessage = "Cancel reason cannot exceed 400 characters.")]
    public string? Reason { get; set; }
}

/// <summary>
/// Customer reservation detail projection including cancellation window eligibility and metadata.
/// </summary>
public sealed record MyReservationDto(
    ReservationDto Reservation,
    bool CanCancel,
    int CancelWindowHoursRequired,
    DateTime? CancelledAtUtc,
    string? CancelReason);

/// <summary>
/// Paginated response wrapper for customer order history (<c>GET /api/me/orders</c>).
/// </summary>
public sealed record PagedCustomerOrdersResponse(
    int Page,
    int PageSize,
    int TotalCount,
    IReadOnlyList<OrderDto> Items);

/// <summary>
/// Payload to cancel a customer's own order while still in <c>Received</c> status.
/// </summary>
public sealed class CancelMyOrderRequest
{
    /// <summary>Optional customer cancellation reason.</summary>
    /// <example>Ordered wrong pickup time by mistake.</example>
    [MaxLength(400, ErrorMessage = "Cancel reason cannot exceed 400 characters.")]
    public string? Reason { get; set; }
}

/// <summary>
/// Payload to submit or edit an authenticated customer review (10 to 1000 chars, rating 1 to 5).
/// </summary>
public sealed class UpsertMyReviewRequest
{
    /// <summary>Star rating between 1 and 5.</summary>
    /// <example>5</example>
    [Range(1, 5, ErrorMessage = "Rating must be between 1 and 5 stars.")]
    public int Rating { get; set; } = 5;

    /// <summary>Review comment (between 10 and 1000 characters).</summary>
    /// <example>Wood-fired ribeye had a deep oak crust and tender medium-rare center.</example>
    [Required(ErrorMessage = "Comment is required.")]
    [StringLength(1000, MinimumLength = 10, ErrorMessage = "Review comment must be between 10 and 1000 characters.")]
    public string Comment { get; set; } = string.Empty;

    /// <summary>Date of the dining visit.</summary>
    /// <example>2026-12-01</example>
    public DateOnly? VisitDate { get; set; }
}

/// <summary>
/// Reply item summary returned in customer review &amp; reply endpoints across all moderation states.
/// </summary>
public sealed record ReviewReplyDto(
    int Id,
    int ReviewId,
    int AuthorUserId,
    string AuthorName,
    string AuthorRole,
    bool IsOfficial,
    string Body,
    ReviewStatus Status,
    DateTime CreatedAtUtc);

/// <summary>
/// Authenticated customer's own review projection including moderation status, admin note, edit timestamp, and replies.
/// </summary>
public sealed record MyReviewDto(
    int Id,
    string AuthorName,
    int Rating,
    string Comment,
    DateOnly VisitDate,
    ReviewStatus Status,
    Language Language,
    bool IsFeatured,
    string? AdminNote,
    DateTime CreatedAtUtc,
    DateTime? EditedAtUtc,
    IReadOnlyList<ReviewReplyDto> Replies);

/// <summary>
/// Request payload to post a reply beneath an <c>Approved</c> review (<c>POST /api/reviews/{reviewId}/replies</c>).
/// </summary>
public sealed class CreateReviewReplyRequest
{
    /// <summary>Reply text content (1 to 500 characters).</summary>
    /// <example>Thank you for dining with us at BRASA!</example>
    [Required(ErrorMessage = "Reply body is required.")]
    [StringLength(500, MinimumLength = 1, ErrorMessage = "Reply body must be between 1 and 500 characters.")]
    public string Body { get; set; } = string.Empty;
}
