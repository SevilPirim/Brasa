// File: Services/DTOs/SuperAdminDtos.cs
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Brasa.Domain.Enums;

namespace Brasa.Services.DTOs;

// ---------- Admin User Management ----------

/// <summary>
/// Staff user summary returned by <c>/api/superadmin/admins</c>.
/// </summary>
public sealed record SuperAdminUserDto(
    int Id,
    string Email,
    string FullName,
    string Role,
    bool IsActive,
    DateTime CreatedAtUtc,
    DateTime? LastLoginUtc,
    int ActiveRefreshTokenCount);

/// <summary>
/// Request payload to provision a new administrator account (<c>POST /api/superadmin/admins</c>).
/// </summary>
public sealed class CreateAdminUserRequest
{
    /// <summary>Staff work email address (must be unique).</summary>
    /// <example>manager.baku@brasa.test</example>
    [Required]
    [EmailAddress]
    [MaxLength(160)]
    public string Email { get; set; } = string.Empty;

    /// <summary>Full display name.</summary>
    /// <example>Nigar Aliyeva</example>
    [Required]
    [MaxLength(120)]
    public string FullName { get; set; } = string.Empty;

    /// <summary>Initial temporary password satisfying ASP.NET Identity complexity requirements (8+ chars, upper, lower, digit).</summary>
    /// <example>TempPass#2026</example>
    [Required]
    [MinLength(8)]
    [MaxLength(100)]
    public string TemporaryPassword { get; set; } = string.Empty;

    /// <summary>Assigned role (<c>Admin</c> default, or <c>SuperAdmin</c>).</summary>
    /// <example>Admin</example>
    [MaxLength(40)]
    public string Role { get; set; } = "Admin";

    /// <summary>Default UI language for this user.</summary>
    public Language Language { get; set; } = Language.En;
}

/// <summary>
/// Request payload for <c>PUT /api/superadmin/admins/{id}/role</c> (supports <c>Admin</c> &lt;-&gt; <c>Customer</c>).
/// </summary>
public sealed class ChangeUserRoleRequest
{
    /// <summary>Target role (<c>Admin</c>, <c>Customer</c>, or <c>SuperAdmin</c>).</summary>
    /// <example>Customer</example>
    [Required]
    [MaxLength(40)]
    public string Role { get; set; } = string.Empty;
}

/// <summary>
/// Request payload to enable or disable an account (<c>PUT .../active</c>).
/// </summary>
public sealed class SetAccountActiveRequest
{
    /// <summary>Desired account enabled status.</summary>
    /// <example>false</example>
    public bool IsActive { get; set; }

    /// <summary>Optional administrative reason recorded in <c>AuditLogs</c>.</summary>
    /// <example>Scheduled leave suspension.</example>
    [MaxLength(300)]
    public string? Reason { get; set; }
}

/// <summary>
/// Request payload for <c>POST /api/superadmin/admins/{id}/reset-password</c>.
/// </summary>
public sealed class ResetAdminPasswordRequest
{
    /// <summary>New temporary password meeting Identity rules.</summary>
    /// <example>ResetPass#2026</example>
    [Required]
    [MinLength(8)]
    [MaxLength(100)]
    public string NewTemporaryPassword { get; set; } = string.Empty;
}

/// <summary>
/// Result returned when an admin account is soft-deleted and optionally anonymized.
/// </summary>
public sealed record DeleteAdminResultDto(
    int UserId,
    string Email,
    bool IsActive,
    bool Anonymized,
    int RefreshTokensRevoked);

// ---------- Customers & GDPR ----------

/// <summary>
/// Paginated customer list row returned by <c>GET /api/superadmin/customers</c>.
/// </summary>
public sealed record SuperAdminCustomerSummaryDto(
    int Id,
    string Email,
    string FullName,
    string? Phone,
    Language Language,
    bool IsActive,
    bool MarketingOptIn,
    DateTime CreatedAtUtc,
    DateTime? LastLoginUtc,
    int ReservationsCount,
    int OrdersCount,
    int ReviewsCount);

/// <summary>
/// Complete customer account detail including saved addresses and lifetime engagement counts.
/// </summary>
public sealed record SuperAdminCustomerDetailDto(
    int Id,
    string Email,
    string FullName,
    string? Phone,
    Language Language,
    bool IsActive,
    bool MarketingOptIn,
    string? Notes,
    string? AvatarUrl,
    DateTime CreatedAtUtc,
    DateTime? LastLoginUtc,
    int ReservationsCount,
    int OrdersCount,
    int ReviewsCount,
    decimal LifetimeSpentUsd,
    decimal LifetimeSpentAzn,
    DateTime? LastOrderUtc,
    DateOnly? LastReservationDate,
    IReadOnlyList<CustomerAddressDto> Addresses);

/// <summary>
/// Confirmation response returned after GDPR customer anonymization (<c>DELETE /api/superadmin/customers/{id}</c>).
/// </summary>
public sealed record CustomerGdprAnonymizeResponse(
    int UserId,
    string AnonymizedEmail,
    bool IsActive,
    int AddressesRemoved,
    int RefreshTokensRevoked,
    int OrdersRetained);

// ---------- Audit Log ----------

/// <summary>
/// Query parameters for searching and exporting <c>AuditLogs</c>.
/// </summary>
public sealed class AuditLogFilterQuery
{
    /// <summary>Optional partial match on actor username, email, or role.</summary>
    public string? User { get; set; }

    /// <summary>Optional exact actor user ID.</summary>
    public int? UserId { get; set; }

    /// <summary>Optional partial match on audit action name.</summary>
    public string? Action { get; set; }

    /// <summary>Optional partial match on target entity name.</summary>
    public string? Entity { get; set; }

    /// <summary>Optional inclusive start UTC date/timestamp.</summary>
    public DateTime? DateFrom { get; set; }

    /// <summary>Optional inclusive end UTC date/timestamp.</summary>
    public DateTime? DateTo { get; set; }

    /// <summary>1-based page number.</summary>
    public int Page { get; set; } = 1;

    /// <summary>Page size (1..100).</summary>
    public int PageSize { get; set; } = 25;
}

/// <summary>
/// Audit trail entry DTO returned by <c>GET /api/superadmin/audit-logs</c>.
/// </summary>
public sealed record AuditLogItemDto(
    int Id,
    int? UserId,
    string UserName,
    string Role,
    string Action,
    string EntityName,
    string? EntityId,
    string DetailsJson,
    string? Ip,
    DateTime CreatedAtUtc);

// ---------- System Configuration & Maintenance ----------

/// <summary>
/// Complete system settings payload including SuperAdmin critical keys and read-only Swagger runtime flag.
/// </summary>
public sealed record SuperAdminSystemSettingsResponse(
    IReadOnlyList<AdminAppSettingDto> Settings,
    bool SwaggerEnabled,
    string EnvironmentName,
    string SwaggerConfigSource);

/// <summary>
/// Summary returned by <c>POST /api/superadmin/system/maintenance/recalculate-ratings</c>.
/// </summary>
public sealed record RecalculateRatingsResponse(
    int ApprovedReviewCount,
    decimal AverageRating,
    IReadOnlyList<ReviewRatingBucketDto> Distribution,
    DateTime RecalculatedAtUtc);

/// <summary>
/// Summary returned by <c>POST /api/superadmin/system/maintenance/purge-soft-deleted</c>.
/// </summary>
public sealed record PurgeSoftDeletedResponse(
    int OlderThanDays,
    DateTime CutoffUtc,
    int PurgedReviewReplies,
    int PurgedReviews,
    int PurgedMenuItems,
    int SkippedMenuItems);

/// <summary>
/// Summary returned by <c>POST /api/superadmin/system/maintenance/expire-gift-cards</c>.
/// </summary>
public sealed record ExpireGiftCardsResponse(
    int ExpiredCount,
    IReadOnlyList<string> ExpiredCodes,
    DateTime ExecutedAtUtc);

/// <summary>
/// Confirmation response returned by hard delete maintenance endpoints.
/// </summary>
public sealed record HardDeleteResponse(
    string EntityName,
    int EntityId,
    int RelatedRecordsCleaned);

// ---------- Global Stats ----------

/// <summary>
/// Lifetime platform statistics returned by <c>GET /api/superadmin/stats/overview</c>.
/// </summary>
public sealed record SuperAdminGlobalStatsDto(
    DateTime GeneratedAtUtc,
    decimal LifetimeRevenueUsd,
    decimal LifetimeRevenueAzn,
    int TotalOrders,
    int ActiveOpenOrders,
    int CancelledOrders,
    int TotalReservations,
    int CancelledReservations,
    int TotalCustomers,
    int ActiveCustomers,
    int TotalAdmins,
    int ApprovedReviewsCount,
    decimal AverageApprovedRating,
    int ActiveGiftCardsCount,
    int NewsletterSubscribersCount);
