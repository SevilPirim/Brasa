// File: Services/Interfaces/ISuperAdminServices.cs
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Domain.Enums;
using Brasa.Services.Common;
using Brasa.Services.DTOs;

namespace Brasa.Services.Interfaces;

/// <summary>
/// SuperAdmin staff account provisioning, role transition, enable/disable, password reset, and soft-delete service.
/// </summary>
public interface ISuperAdminAdminService
{
    /// <summary>Lists all staff users assigned <c>SuperAdmin</c> or <c>Admin</c> roles.</summary>
    Task<Result<IReadOnlyList<SuperAdminUserDto>>> GetAdminsAsync(CancellationToken cancellationToken = default);

    /// <summary>Creates a new Admin or SuperAdmin user with temporary password and audit entry.</summary>
    Task<Result<SuperAdminUserDto>> CreateAdminAsync(
        int actorUserId,
        CreateAdminUserRequest request,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>Changes a user's role (<c>Admin &lt;-&gt; Customer</c>) while enforcing self-role and last-SuperAdmin guards.</summary>
    Task<Result<SuperAdminUserDto>> ChangeRoleAsync(
        int actorUserId,
        int targetUserId,
        ChangeUserRoleRequest request,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>Enables or disables an admin user and revokes active refresh tokens when disabled.</summary>
    Task<Result<SuperAdminUserDto>> SetActiveAsync(
        int actorUserId,
        int targetUserId,
        SetAccountActiveRequest request,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>Resets an administrator account's temporary password and revokes existing sessions.</summary>
    Task<Result> ResetPasswordAsync(
        int actorUserId,
        int targetUserId,
        ResetAdminPasswordRequest request,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>Soft-deletes an admin user (<c>IsActive=false</c>, revokes tokens) with optional anonymization.</summary>
    Task<Result<DeleteAdminResultDto>> SoftDeleteAdminAsync(
        int actorUserId,
        int targetUserId,
        bool anonymize,
        Language language,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// SuperAdmin customer oversight and GDPR-compliant profile anonymization service.
/// </summary>
public interface ISuperAdminCustomerService
{
    /// <summary>Lists paginated customers with optional search and activity counts.</summary>
    Task<Result<PagedResult<SuperAdminCustomerSummaryDto>>> ListCustomersAsync(
        string? search,
        bool? isActive,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    /// <summary>Gets complete customer profile, addresses, lifetime totals, and activity counts.</summary>
    Task<Result<SuperAdminCustomerDetailDto>> GetCustomerByIdAsync(
        int customerId,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>Enables or disables a customer account and revokes active refresh tokens on disable.</summary>
    Task<Result<SuperAdminCustomerSummaryDto>> SetCustomerActiveAsync(
        int customerId,
        SetAccountActiveRequest request,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>Performs GDPR-style anonymization of user and profile PII while retaining financial orders.</summary>
    Task<Result<CustomerGdprAnonymizeResponse>> AnonymizeCustomerAsync(
        int customerId,
        Language language,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// SuperAdmin security &amp; operational <c>AuditLogs</c> query and CSV export service.
/// </summary>
public interface ISuperAdminAuditLogService
{
    /// <summary>Queries paginated audit logs with user, action, entity, and date range filters.</summary>
    Task<Result<PagedResult<AuditLogItemDto>>> QueryAsync(
        AuditLogFilterQuery query,
        CancellationToken cancellationToken = default);

    /// <summary>Exports filtered audit logs to UTF-8 BOM CSV bytes and logs an audit entry.</summary>
    Task<byte[]> ExportCsvAsync(
        AuditLogFilterQuery query,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// SuperAdmin full system configuration, maintenance jobs, and permanent hard-delete service.
/// </summary>
public interface ISuperAdminSystemService
{
    /// <summary>Lists all <c>AppSettings</c> (including critical keys) and the read-only <c>Swagger:Enabled</c> status.</summary>
    Task<Result<SuperAdminSystemSettingsResponse>> GetAllSettingsAsync(CancellationToken cancellationToken = default);

    /// <summary>Updates any editable <c>AppSetting</c> key (including critical system keys) with typed validation.</summary>
    Task<Result<SuperAdminSystemSettingsResponse>> UpdateSettingsAsync(
        UpdateAdminSettingsRequest request,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>Recalculates aggregate approved rating statistics across all active approved reviews.</summary>
    Task<Result<RecalculateRatingsResponse>> RecalculateRatingsAsync(CancellationToken cancellationToken = default);

    /// <summary>Permanently purges soft-deleted reviews, review replies, and menu items older than <paramref name="olderThanDays"/>.</summary>
    Task<Result<PurgeSoftDeletedResponse>> PurgeSoftDeletedAsync(
        int olderThanDays,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>Expires all active gift cards past their expiration timestamp.</summary>
    Task<Result<ExpireGiftCardsResponse>> ExpireGiftCardsAsync(CancellationToken cancellationToken = default);

    /// <summary>Permanently hard-deletes a review (and cascaded replies) bypassing global soft-delete filters.</summary>
    Task<Result<HardDeleteResponse>> HardDeleteReviewAsync(int reviewId, CancellationToken cancellationToken = default);

    /// <summary>Permanently hard-deletes a menu dish cleanly (preserving historical OrderItem snapshots via SetNull).</summary>
    Task<Result<HardDeleteResponse>> HardDeleteMenuItemAsync(int menuItemId, CancellationToken cancellationToken = default);
}

/// <summary>
/// SuperAdmin global platform lifetime statistics and JSON/CSV export service.
/// </summary>
public interface ISuperAdminStatsService
{
    /// <summary>Computes lifetime global KPI totals across revenue, orders, reservations, customers, admins, and ratings.</summary>
    Task<Result<SuperAdminGlobalStatsDto>> GetOverviewAsync(CancellationToken cancellationToken = default);

    /// <summary>Exports global platform statistics to UTF-8 BOM CSV bytes and logs an audit entry.</summary>
    Task<byte[]> ExportCsvAsync(CancellationToken cancellationToken = default);
}
