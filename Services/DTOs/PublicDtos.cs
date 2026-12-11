// File: Services/DTOs/PublicDtos.cs
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Brasa.Domain.Enums;

namespace Brasa.Services.DTOs;

/// <summary>
/// Public review submission request (created in Pending status for moderation).
/// </summary>
public sealed record SubmitReviewRequest
{
    /// <summary>Guest display name.</summary>
    [Required(ErrorMessage = "Name is required.")]
    [MaxLength(100, ErrorMessage = "Name cannot exceed 100 characters.")]
    public string AuthorName { get; init; } = string.Empty;

    /// <summary>Star rating from 1 to 5.</summary>
    [Range(1, 5, ErrorMessage = "Rating must be between 1 and 5.")]
    public int Rating { get; init; }

    /// <summary>Guest review text.</summary>
    [Required(ErrorMessage = "Review comment is required.")]
    [MaxLength(1000, ErrorMessage = "Review comment cannot exceed 1000 characters.")]
    public string Comment { get; init; } = string.Empty;

    /// <summary>Date of the dining visit.</summary>
    public DateOnly? VisitDate { get; init; }
}

/// <summary>
/// Approved reply displayed publicly beneath an approved guest review.
/// Official restaurant staff responses carry <see cref="IsOfficial"/> = true.
/// </summary>
public sealed record PublicReviewReplyDto(
    int Id,
    string AuthorName,
    string AuthorRole,
    bool IsOfficial,
    string Body,
    DateTime CreatedAtUtc);

/// <summary>
/// Approved review item projection including approved official and guest replies.
/// </summary>
public sealed record ReviewDto(
    int Id,
    string AuthorName,
    int Rating,
    string Comment,
    DateOnly VisitDate,
    Language Language,
    bool IsFeatured,
    DateTime CreatedAtUtc,
    IReadOnlyList<PublicReviewReplyDto>? Replies = null);

/// <summary>
/// Per-star review breakdown bucket.
/// </summary>
public sealed record ReviewRatingBucketDto(
    int Stars,
    int Count,
    int Percentage);

/// <summary>
/// Aggregate statistics across all approved reviews.
/// </summary>
public sealed record ReviewSummaryDto(
    decimal AverageRating,
    int TotalCount,
    IReadOnlyList<ReviewRatingBucketDto> Distribution);

/// <summary>
/// Combined summary and paginated list of approved public reviews.
/// </summary>
public sealed record PublicReviewsResponseDto(
    ReviewSummaryDto Summary,
    int Page,
    int PageSize,
    int FilteredCount,
    IReadOnlyList<ReviewDto> Items);

/// <summary>
/// Public contact inquiry submission payload with honeypot anti-spam trap.
/// </summary>
public sealed record SubmitContactRequest
{
    /// <summary>Sender full name.</summary>
    [Required(ErrorMessage = "Name is required.")]
    [MaxLength(120, ErrorMessage = "Name cannot exceed 120 characters.")]
    public string Name { get; init; } = string.Empty;

    /// <summary>Sender email address or phone number.</summary>
    [Required(ErrorMessage = "Email or phone is required.")]
    [MaxLength(160, ErrorMessage = "Contact cannot exceed 160 characters.")]
    public string Contact { get; init; } = string.Empty;

    /// <summary>Inquiry subject line.</summary>
    [Required(ErrorMessage = "Subject is required.")]
    [MaxLength(160, ErrorMessage = "Subject cannot exceed 160 characters.")]
    public string Subject { get; init; } = string.Empty;

    /// <summary>Inquiry message content.</summary>
    [Required(ErrorMessage = "Message is required.")]
    [MaxLength(2000, ErrorMessage = "Message cannot exceed 2000 characters.")]
    public string Message { get; init; } = string.Empty;

    /// <summary>Hidden honeypot anti-spam field; must remain empty for legitimate submissions.</summary>
    [MaxLength(200)]
    public string? Website { get; init; }
}

/// <summary>
/// Confirmation response after submitting a contact message.
/// </summary>
public sealed record ContactSubmissionDto(
    int Id,
    DateTime CreatedAtUtc,
    string ConfirmationMessage);

/// <summary>
/// Newsletter subscription request.
/// </summary>
public sealed record SubscribeNewsletterRequest
{
    /// <summary>Subscriber email address.</summary>
    [Required(ErrorMessage = "Email address is required.")]
    [EmailAddress(ErrorMessage = "Please provide a valid email address.")]
    [MaxLength(160, ErrorMessage = "Email cannot exceed 160 characters.")]
    public string Email { get; init; } = string.Empty;
}

/// <summary>
/// Newsletter subscription outcome including complimentary first-visit dessert status.
/// </summary>
public sealed record NewsletterSubscriptionDto(
    string Email,
    bool AlreadySubscribed,
    bool HasFirstVisitFreeDessert,
    string? FreeDessertCode,
    Language Language,
    DateTime SubscribedAtUtc,
    string Message);

/// <summary>
/// Localized statistic item for the About section.
/// </summary>
public sealed record AboutStatDto(
    int Id,
    string Value,
    string Label,
    string? Unit,
    int SortOrder);

/// <summary>
/// Localized About CMS payload.
/// </summary>
public sealed record AboutSectionDto(
    string Title,
    string? Subtitle,
    string StoryParagraph1,
    string StoryParagraph2,
    string StoryParagraph3,
    string Philosophy,
    string ChefName,
    string ChefRole,
    string ChefQuote,
    string PrimaryImageUrl,
    string? SecondaryImageUrl,
    string? ChefImageUrl,
    IReadOnlyList<AboutStatDto> Stats);

/// <summary>
/// Localized venue details with live open/closed calculation.
/// </summary>
public sealed record RestaurantInfoDto(
    string BrandName,
    string Address,
    string Phone,
    string Email,
    string WorkingHours,
    TimeSpan OpeningTime,
    TimeSpan KitchenClosingTime,
    TimeSpan ClosingTime,
    decimal Latitude,
    decimal Longitude,
    int MapZoom,
    string? InstagramUrl,
    string? Tagline,
    bool IsOpenNow,
    bool IsKitchenOpenNow,
    string OpenStatusLabel,
    DateTimeOffset CurrentLocalTime);
