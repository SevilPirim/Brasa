// File: Areas/Admin/Services/IAdminOperationsServices.cs
using System;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Areas.Admin.Models;
using Brasa.Domain.Enums;
using Brasa.Services.Common;
using Brasa.Services.DTOs;

namespace Brasa.Areas.Admin.Services;

/// <summary>
/// Admin reservation operations: day grid, status transitions, table reassignment with conflict checks, and cancellation.
/// </summary>
public interface IAdminReservationService
{
    /// <summary>Loads the table-by-slot day grid and paginated reservations list.</summary>
    Task<AdminReservationsViewModel> GetReservationsAsync(
        DateOnly date,
        DiningArea? area,
        ReservationStatus? status,
        string? search,
        int page = 1,
        int pageSize = 15,
        CancellationToken cancellationToken = default);

    /// <summary>Updates reservation status with audit logging.</summary>
    Task<Result> UpdateStatusAsync(
        int id,
        ReservationStatus status,
        string actor,
        CancellationToken cancellationToken = default);

    /// <summary>Reassigns a reservation to another table while enforcing capacity and slot conflict rules.</summary>
    Task<Result> ReassignTableAsync(
        int id,
        int? tableId,
        string? staffNotes,
        string actor,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Admin order management: live status board, step advancement, cancellation, and kitchen ticket view.
/// </summary>
public interface IAdminOrderService
{
    /// <summary>Loads the live status Kanban board and paginated orders ledger.</summary>
    Task<AdminOrdersViewModel> GetOrdersAsync(
        OrderStatus? status,
        OrderType? orderType,
        string? search,
        int page = 1,
        int pageSize = 15,
        CancellationToken cancellationToken = default);

    /// <summary>Advances an order to its next fulfillment status and records audit history.</summary>
    Task<Result<OrderStatus>> AdvanceStatusAsync(
        int id,
        string actor,
        CancellationToken cancellationToken = default);

    /// <summary>Cancels an open order with reason and audit trail.</summary>
    Task<Result> CancelOrderAsync(
        int id,
        string? reason,
        string actor,
        CancellationToken cancellationToken = default);

    /// <summary>Loads full order details for thermal/kitchen ticket printing.</summary>
    Task<Result<OrderDto>> GetOrderTicketAsync(
        int id,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Admin review moderation, bulk actions, contact inbox, newsletter export, gift cards, and site configuration.
/// </summary>
public interface IAdminCommunityAndConfigService
{
    /// <summary>Loads paginated reviews with approved rating summary.</summary>
    Task<AdminReviewsViewModel> GetReviewsAsync(
        ReviewStatus? status,
        string? search,
        bool showDeleted,
        int page = 1,
        int pageSize = 15,
        CancellationToken cancellationToken = default);

    /// <summary>Updates moderation status and optional note for a single review.</summary>
    Task<Result> ModerateReviewAsync(
        int id,
        ReviewStatus status,
        string? moderationNote,
        string actor,
        CancellationToken cancellationToken = default);

    /// <summary>Toggles featured pin state of a review.</summary>
    Task<Result<bool>> ToggleReviewFeaturedAsync(
        int id,
        string actor,
        CancellationToken cancellationToken = default);

    /// <summary>Soft-deletes or restores a review.</summary>
    Task<Result> SetReviewDeletedAsync(
        int id,
        bool isDeleted,
        string actor,
        CancellationToken cancellationToken = default);

    /// <summary>Applies Approve, Reject, or Delete across multiple selected review IDs.</summary>
    Task<Result<int>> BulkModerateReviewsAsync(
        int[] selectedIds,
        string bulkAction,
        string actor,
        CancellationToken cancellationToken = default);

    /// <summary>Loads paginated contact messages and unread count.</summary>
    Task<AdminContactInboxViewModel> GetMessagesAsync(
        bool? unreadOnly,
        string? search,
        int page = 1,
        int pageSize = 15,
        CancellationToken cancellationToken = default);

    /// <summary>Marks a contact message as read or unread.</summary>
    Task<Result> SetMessageReadAsync(
        int id,
        bool isRead,
        string actor,
        CancellationToken cancellationToken = default);

    /// <summary>Deletes a contact message permanently.</summary>
    Task<Result> DeleteMessageAsync(
        int id,
        string actor,
        CancellationToken cancellationToken = default);

    /// <summary>Loads paginated newsletter subscribers.</summary>
    Task<AdminNewsletterViewModel> GetSubscribersAsync(
        string? search,
        Language? language,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default);

    /// <summary>Toggles first-visit dessert redemption status for a subscriber.</summary>
    Task<Result<bool>> ToggleDessertRedeemedAsync(
        int id,
        string actor,
        CancellationToken cancellationToken = default);

    /// <summary>Exports filtered subscribers as an RFC 4180 UTF-8 CSV byte array.</summary>
    Task<byte[]> ExportSubscribersCsvAsync(
        string? search,
        Language? language,
        CancellationToken cancellationToken = default);

    /// <summary>Loads paginated issued digital gift cards.</summary>
    Task<AdminGiftCardsViewModel> GetGiftCardsAsync(
        GiftCardStatus? status,
        string? search,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default);

    /// <summary>Updates a gift card status (Active, Redeemed, Expired).</summary>
    Task<Result> UpdateGiftCardStatusAsync(
        int id,
        GiftCardStatus status,
        string actor,
        CancellationToken cancellationToken = default);

    /// <summary>Loads all <c>AppSettings</c> for editing.</summary>
    Task<AdminAppSettingsViewModel> GetSettingsAsync(CancellationToken cancellationToken = default);

    /// <summary>Validates and saves updated <c>AppSettings</c> values.</summary>
    Task<Result> SaveSettingsAsync(
        AdminAppSettingsViewModel model,
        string actor,
        CancellationToken cancellationToken = default);

    /// <summary>Loads <c>RestaurantInfo</c> for bilingual editing.</summary>
    Task<AdminRestaurantInfoEditViewModel> GetRestaurantInfoAsync(CancellationToken cancellationToken = default);

    /// <summary>Saves updated <c>RestaurantInfo</c> details.</summary>
    Task<Result> SaveRestaurantInfoAsync(
        AdminRestaurantInfoEditViewModel model,
        string actor,
        CancellationToken cancellationToken = default);
}
