// File: Services/Interfaces/IAdminApiServices.cs
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Domain.Enums;
using Brasa.Services.Common;
using Brasa.Services.DTOs;

namespace Brasa.Services.Interfaces;

/// <summary>
/// Admin analytics and live audit feed service powering <c>/api/admin/dashboard/**</c>.
/// </summary>
public interface IAdminDashboardApiService
{
    /// <summary>Gets live operational KPI summary for today.</summary>
    Task<Result<AdminDashboardSummaryDto>> GetSummaryAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets daily reservation created/cancelled/completed/no-show counts over <paramref name="days"/>.</summary>
    Task<Result<IReadOnlyList<ReservationTrendPointDto>>> GetReservationsTrendAsync(
        int days,
        CancellationToken cancellationToken = default);

    /// <summary>Gets daily USD/AZN revenue totals over <paramref name="days"/>.</summary>
    Task<Result<IReadOnlyList<RevenueTrendPointDto>>> GetRevenueTrendAsync(
        int days,
        CancellationToken cancellationToken = default);

    /// <summary>Gets top ordered menu dishes ranked by total sold quantity.</summary>
    Task<Result<IReadOnlyList<TopDishDto>>> GetTopDishesAsync(
        int take,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>Gets monthly average rating progression across approved guest reviews.</summary>
    Task<Result<IReadOnlyList<RatingTrendPointDto>>> GetRatingTrendAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets the 20 latest operational activity events from <c>AuditLogs</c>.</summary>
    Task<Result<IReadOnlyList<LiveActivityEventDto>>> GetLiveFeedAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Admin reservation operations API service (<c>/api/admin/reservations/**</c>).
/// </summary>
public interface IAdminReservationsApiService
{
    /// <summary>Lists paginated/filtered/sorted reservations.</summary>
    Task<Result<PagedResult<AdminApiReservationDto>>> ListAsync(
        AdminReservationFilterQuery query,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>Gets a single reservation by ID.</summary>
    Task<Result<AdminApiReservationDto>> GetByIdAsync(
        int id,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>Updates reservation status with conflict checks and audit logging.</summary>
    Task<Result<AdminApiReservationDto>> UpdateStatusAsync(
        int id,
        UpdateAdminReservationStatusRequest request,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>Reassigns table on a reservation inside a conflict-checked transaction.</summary>
    Task<Result<AdminApiReservationDto>> ReassignTableAsync(
        int id,
        ReassignReservationTableRequest request,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>Cancels any reservation immediately as staff.</summary>
    Task<Result<AdminApiReservationDto>> CancelAsync(
        int id,
        AdminCancelReasonRequest request,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>Creates a new reservation for a guest using core booking rules.</summary>
    Task<Result<AdminApiReservationDto>> CreateAsync(
        AdminCreateReservationRequest request,
        Language language,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Admin order management API service (<c>/api/admin/orders/**</c>).
/// </summary>
public interface IAdminOrdersApiService
{
    /// <summary>Gets live kitchen board grouped by status and paginated order ledger.</summary>
    Task<Result<AdminOrdersBoardApiResponse>> GetBoardAsync(
        OrderStatus? status,
        OrderType? orderType,
        string? search,
        int page,
        int pageSize,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>Gets full order details and progression steps by ID.</summary>
    Task<Result<OrderTrackingDto>> GetByIdAsync(
        int id,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>Advances order status along Delivery or Pickup flow and logs an audit entry.</summary>
    Task<Result<OrderDto>> AdvanceStatusAsync(
        int id,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>Cancels a non-terminal order with reason and logs an audit entry.</summary>
    Task<Result<OrderDto>> CancelOrderAsync(
        int id,
        AdminCancelReasonRequest request,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>Builds a printable JSON ticket projection for an order.</summary>
    Task<Result<AdminOrderTicketDto>> GetTicketAsync(
        int id,
        Language language,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Admin review and reply moderation API service (<c>/api/admin/reviews/**</c>).
/// </summary>
public interface IAdminReviewsApiService
{
    /// <summary>Lists reviews filtered by status, search, and soft-delete state.</summary>
    Task<Result<PagedResult<AdminApiReviewDto>>> ListAsync(
        ReviewStatus? status,
        string? search,
        bool includeDeleted,
        int page,
        int pageSize,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>Approves or rejects a single review.</summary>
    Task<Result<AdminApiReviewDto>> ModerateAsync(
        int id,
        ReviewStatus targetStatus,
        string? note,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>Soft-deletes a review.</summary>
    Task<Result> SoftDeleteAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Applies bulk Approve, Reject, or Delete across review IDs.</summary>
    Task<Result<int>> BulkModerateAsync(
        BulkReviewModerationRequest request,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>Updates the staff <c>AdminNote</c> on a review.</summary>
    Task<Result<AdminApiReviewDto>> UpdateAdminNoteAsync(
        int id,
        UpdateReviewAdminNoteRequest request,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>Lists pending non-deleted review replies awaiting moderation.</summary>
    Task<Result<PagedResult<AdminApiReviewReplyDto>>> GetPendingRepliesAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    /// <summary>Approves or rejects a review reply.</summary>
    Task<Result<ReviewReplyDto>> ModerateReplyAsync(
        int replyId,
        ReviewStatus targetStatus,
        CancellationToken cancellationToken = default);

    /// <summary>Soft-deletes a review reply.</summary>
    Task<Result> SoftDeleteReplyAsync(int replyId, CancellationToken cancellationToken = default);

    /// <summary>Posts an immediate official approved reply beneath a review.</summary>
    Task<Result<ReviewReplyDto>> PostOfficialReplyAsync(
        int reviewId,
        CreateReviewReplyRequest request,
        Language language,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Admin contact inbox and newsletter subscriber management API service.
/// </summary>
public interface IAdminInboxAndNewsletterApiService
{
    /// <summary>Lists paginated contact messages with unread filter.</summary>
    Task<Result<AdminContactInboxApiResponse>> GetMessagesAsync(
        bool? isRead,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    /// <summary>Sets read/unread state on a contact message.</summary>
    Task<Result<AdminApiContactMessageDto>> SetMessageReadAsync(
        int id,
        bool isRead,
        CancellationToken cancellationToken = default);

    /// <summary>Deletes a contact message.</summary>
    Task<Result> DeleteMessageAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Lists paginated newsletter subscribers.</summary>
    Task<Result<PagedResult<AdminApiNewsletterDto>>> GetSubscribersAsync(
        string? search,
        Language? language,
        bool? activeOnly,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    /// <summary>Exports matching newsletter subscribers to UTF-8 BOM CSV bytes and records an audit entry.</summary>
    Task<byte[]> ExportSubscribersCsvAsync(
        string? search,
        Language? language,
        bool? activeOnly,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Admin catalog CRUD service for menu categories, dishes, option links, availability, soft delete, and ordering.
/// </summary>
public interface IAdminMenuApiService
{
    /// <summary>Lists all menu categories ordered by SortOrder.</summary>
    Task<Result<IReadOnlyList<AdminApiMenuCategoryDto>>> GetCategoriesAsync(CancellationToken cancellationToken = default);

    /// <summary>Creates a new menu category.</summary>
    Task<Result<AdminApiMenuCategoryDto>> CreateCategoryAsync(
        SaveMenuCategoryApiRequest request,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>Updates an existing menu category.</summary>
    Task<Result<AdminApiMenuCategoryDto>> UpdateCategoryAsync(
        int id,
        SaveMenuCategoryApiRequest request,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>Toggles category active visibility.</summary>
    Task<Result<AdminApiMenuCategoryDto>> ToggleCategoryActiveAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Reorders categories by explicit ID list or SortOrder map.</summary>
    Task<Result<IReadOnlyList<AdminApiMenuCategoryDto>>> ReorderCategoriesAsync(
        ReorderIdsRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Lists all reusable customization options.</summary>
    Task<Result<IReadOnlyList<AdminMenuOptionDto>>> GetOptionsAsync(CancellationToken cancellationToken = default);

    /// <summary>Lists paginated menu items.</summary>
    Task<Result<PagedResult<AdminApiMenuItemDto>>> GetItemsAsync(
        int? categoryId,
        string? search,
        bool includeDeleted,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    /// <summary>Creates a menu dish and assigns option links.</summary>
    Task<Result<AdminApiMenuItemDto>> CreateItemAsync(
        SaveMenuItemApiRequest request,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>Updates a menu dish and synchronizes option links.</summary>
    Task<Result<AdminApiMenuItemDto>> UpdateItemAsync(
        int id,
        SaveMenuItemApiRequest request,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>Toggles dish availability.</summary>
    Task<Result<AdminApiMenuItemDto>> ToggleItemAvailabilityAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Soft-deletes an active dish.</summary>
    Task<Result> SoftDeleteItemAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Restores a previously soft-deleted dish.</summary>
    Task<Result<AdminApiMenuItemDto>> RestoreItemAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Updates <c>SortOrder</c> across submitted dishes.</summary>
    Task<Result> ReorderItemsAsync(ReorderIdsRequest request, CancellationToken cancellationToken = default);
}

/// <summary>
/// Admin About CMS, RestaurantInfo, Gift Cards, and non-critical AppSettings API service.
/// </summary>
public interface IAdminContentAndConfigApiService
{
    /// <summary>Loads About CMS section content and ordered stats.</summary>
    Task<Result<AdminAboutApiDto>> GetAboutAsync(CancellationToken cancellationToken = default);

    /// <summary>Updates About narrative, chef highlight, and imagery.</summary>
    Task<Result<AdminAboutApiDto>> UpdateAboutAsync(
        UpdateAboutSectionApiRequest request,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>Adds a new About statistic card.</summary>
    Task<Result<AdminAboutStatDto>> AddStatAsync(
        SaveAboutStatApiRequest request,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>Updates an existing About statistic card.</summary>
    Task<Result<AdminAboutStatDto>> UpdateStatAsync(
        int statId,
        SaveAboutStatApiRequest request,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>Removes an About statistic card.</summary>
    Task<Result> DeleteStatAsync(int statId, CancellationToken cancellationToken = default);

    /// <summary>Reorders About statistic cards.</summary>
    Task<Result<IReadOnlyList<AdminAboutStatDto>>> ReorderStatsAsync(
        ReorderIdsRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Gets current bilingual restaurant venue details and hours.</summary>
    Task<Result<RestaurantInfoApiModel>> GetRestaurantInfoAsync(CancellationToken cancellationToken = default);

    /// <summary>Updates restaurant venue details and hours.</summary>
    Task<Result<RestaurantInfoApiModel>> UpdateRestaurantInfoAsync(
        RestaurantInfoApiModel request,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>Lists paginated digital gift cards.</summary>
    Task<Result<PagedResult<AdminApiGiftCardDto>>> GetGiftCardsAsync(
        GiftCardStatus? status,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    /// <summary>Updates gift card redemption status.</summary>
    Task<Result<AdminApiGiftCardDto>> UpdateGiftCardStatusAsync(
        int id,
        UpdateGiftCardStatusRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Gets non-critical operational AppSettings editable by Admin staff.</summary>
    Task<Result<IReadOnlyList<AdminAppSettingDto>>> GetNonCriticalSettingsAsync(CancellationToken cancellationToken = default);

    /// <summary>Updates non-critical operational AppSettings (rejecting SuperAdmin-only critical keys).</summary>
    Task<Result<IReadOnlyList<AdminAppSettingDto>>> UpdateNonCriticalSettingsAsync(
        UpdateAdminSettingsRequest request,
        Language language,
        CancellationToken cancellationToken = default);
}
