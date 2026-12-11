// File: Services/Interfaces/PublicServiceInterfaces.cs
using System.Threading;
using System.Threading.Tasks;
using Brasa.Domain.Enums;
using Brasa.Services.Common;
using Brasa.Services.DTOs;

namespace Brasa.Services.Interfaces;

/// <summary>
/// Handles public guest review submissions, approved listing, and rating summary analytics.
/// </summary>
public interface IReviewService
{
    /// <summary>
    /// Persists a new guest review in <see cref="ReviewStatus.Pending"/> state for staff moderation.
    /// </summary>
    Task<Result<ReviewDto>> SubmitReviewAsync(
        SubmitReviewRequest request,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns approved public reviews and overall rating breakdown.
    /// </summary>
    Task<Result<PublicReviewsResponseDto>> GetPublicReviewsAsync(
        Language language,
        int? ratingFilter = null,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Computes aggregate average rating (1 decimal), total approved count, and per-star distribution.
    /// </summary>
    Task<Result<ReviewSummaryDto>> GetSummaryAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Processes public contact inquiries with honeypot and rate-limit anti-spam protection.
/// </summary>
public interface IContactService
{
    /// <summary>
    /// Validates anti-spam protections and saves a new <c>ContactMessage</c>.
    /// </summary>
    Task<Result<ContactSubmissionDto>> SubmitMessageAsync(
        SubmitContactRequest request,
        string? rateLimitKey,
        Language language,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Manages duplicate-safe newsletter signups and first-visit free dessert voucher assignment.
/// </summary>
public interface INewsletterService
{
    /// <summary>
    /// Subscribes an email address idempotently while preserving first-visit dessert entitlement.
    /// </summary>
    Task<Result<NewsletterSubscriptionDto>> SubscribeAsync(
        SubscribeNewsletterRequest request,
        Language language,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Provides localized About CMS narrative, chef highlight, and statistics.
/// </summary>
public interface IAboutService
{
    /// <summary>
    /// Retrieves the active About section and ordered statistic cards.
    /// </summary>
    Task<Result<AboutSectionDto>> GetAboutAsync(
        Language language,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Provides localized venue contact info, hours, map coordinates, and real-clock open/closed calculation.
/// </summary>
public interface IRestaurantInfoService
{
    /// <summary>
    /// Retrieves venue info enriched with live open/closed status evaluated against the current clock.
    /// </summary>
    Task<Result<RestaurantInfoDto>> GetInfoAsync(
        Language language,
        CancellationToken cancellationToken = default);
}
