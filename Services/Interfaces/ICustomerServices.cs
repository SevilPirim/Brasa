// File: Services/Interfaces/ICustomerServices.cs
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Domain.Enums;
using Brasa.Services.Common;
using Brasa.Services.DTOs;

namespace Brasa.Services.Interfaces;

/// <summary>
/// Manages authenticated customer profile settings, avatar URL, and single-default saved addresses.
/// </summary>
public interface ICustomerProfileService
{
    /// <summary>Gets the customer profile and ordered saved addresses.</summary>
    Task<Result<CustomerProfileDto>> GetProfileAsync(
        int userId,
        CancellationToken cancellationToken = default);

    /// <summary>Updates profile fields and logs an audit entry.</summary>
    Task<Result<CustomerProfileDto>> UpdateProfileAsync(
        int userId,
        UpdateCustomerProfileRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Updates or clears the customer's avatar URL and logs an audit entry.</summary>
    Task<Result<CustomerProfileDto>> UpdateAvatarAsync(
        int userId,
        UpdateAvatarRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Lists all saved addresses for the customer (default address first).</summary>
    Task<Result<IReadOnlyList<CustomerAddressDto>>> GetAddressesAsync(
        int userId,
        CancellationToken cancellationToken = default);

    /// <summary>Creates a new saved address, enforcing single-default invariants and writing an audit log.</summary>
    Task<Result<CustomerAddressDto>> CreateAddressAsync(
        int userId,
        SaveCustomerAddressRequest request,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>Updates an existing saved address owned by the caller.</summary>
    Task<Result<CustomerAddressDto>> UpdateAddressAsync(
        int userId,
        int addressId,
        SaveCustomerAddressRequest request,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>Deletes a saved address owned by the caller, promoting another default if needed.</summary>
    Task<Result> DeleteAddressAsync(
        int userId,
        int addressId,
        Language language,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Manages authenticated customer table reservations with 2h/24h self-cancellation windows.
/// </summary>
public interface IMyReservationsService
{
    /// <summary>Creates a reservation linked to <paramref name="userId"/> via core reservation rules.</summary>
    Task<Result<MyReservationDto>> CreateAsync(
        int userId,
        CreateMyReservationRequest request,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>Lists caller reservations filtered by <c>upcoming</c>, <c>past</c>, <c>cancelled</c>, or <c>all</c>.</summary>
    Task<Result<IReadOnlyList<MyReservationDto>>> ListAsync(
        int userId,
        string? filter,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>Gets details of a single reservation owned by <paramref name="userId"/>.</summary>
    Task<Result<MyReservationDto>> GetByCodeAsync(
        int userId,
        string code,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>Cancels a customer's Confirmed reservation when notice hours satisfy 2h normal / 24h private dining windows.</summary>
    Task<Result<MyReservationDto>> CancelAsync(
        int userId,
        string code,
        CancelMyReservationRequest request,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>Generates an RFC 5545 <c>.ics</c> file for a reservation owned by <paramref name="userId"/>.</summary>
    Task<Result<(string FileName, string Content)>> BuildIcsAsync(
        int userId,
        string code,
        Language language,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Manages authenticated customer order history, live tracking, early cancellation, and cart reorder.
/// </summary>
public interface IMyOrdersService
{
    /// <summary>Lists paginated orders placed by <paramref name="userId"/>.</summary>
    Task<Result<PagedCustomerOrdersResponse>> ListAsync(
        int userId,
        int page,
        int pageSize,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>Retrieves full tracking details and step progression for an order owned by <paramref name="userId"/>.</summary>
    Task<Result<OrderTrackingDto>> GetByOrderNumberAsync(
        int userId,
        string orderNumber,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>Cancels a customer order strictly while still in <c>Received</c> status.</summary>
    Task<Result<OrderTrackingDto>> CancelAsync(
        int userId,
        string orderNumber,
        CancelMyOrderRequest request,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>Re-adds available lines from a previous order back into the customer's cart with warnings for unavailable dishes.</summary>
    Task<Result<CartResponse>> ReorderAsync(
        int userId,
        string orderNumber,
        Language language,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Manages authenticated customer reviews (create with 24h limit, list own, edit back to Pending, soft-delete).
/// </summary>
public interface IMyReviewsService
{
    /// <summary>Creates a new review (10-1000 chars, max 1 per 24h, initial Pending status).</summary>
    Task<Result<MyReviewDto>> CreateAsync(
        int userId,
        UpsertMyReviewRequest request,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>Lists all non-deleted reviews authored by <paramref name="userId"/> across every moderation status.</summary>
    Task<Result<IReadOnlyList<MyReviewDto>>> ListAsync(
        int userId,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>Updates caller's own review, resetting status to Pending and stamping <c>EditedAtUtc</c>.</summary>
    Task<Result<MyReviewDto>> UpdateAsync(
        int userId,
        int reviewId,
        UpsertMyReviewRequest request,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>Soft-deletes a review authored by <paramref name="userId"/>.</summary>
    Task<Result> DeleteAsync(
        int userId,
        int reviewId,
        Language language,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Manages customer and official restaurant replies beneath guest reviews (max depth 1).
/// </summary>
public interface IReviewReplyService
{
    /// <summary>Creates a reply on an Approved review (Admin/SuperAdmin => Approved + IsOfficial; Customer => respects ModerateCustomerReplies).</summary>
    Task<Result<ReviewReplyDto>> CreateReplyAsync(
        int authorUserId,
        string authorRole,
        int reviewId,
        CreateReviewReplyRequest request,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>Soft-deletes a reply when caller is the reply author, parent review owner, Admin, or SuperAdmin.</summary>
    Task<Result> DeleteReplyAsync(
        int callerUserId,
        string callerRole,
        int replyId,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>Lists all non-deleted replies authored by <paramref name="userId"/>.</summary>
    Task<Result<IReadOnlyList<ReviewReplyDto>>> GetMyRepliesAsync(
        int userId,
        CancellationToken cancellationToken = default);

    /// <summary>Lists all non-deleted replies (including Pending/Rejected) beneath a review owned by <paramref name="userId"/>.</summary>
    Task<Result<IReadOnlyList<ReviewReplyDto>>> GetRepliesForMyReviewAsync(
        int userId,
        int reviewId,
        Language language,
        CancellationToken cancellationToken = default);
}
