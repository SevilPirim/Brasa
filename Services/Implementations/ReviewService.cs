// File: Services/Implementations/ReviewService.cs
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Data;
using Brasa.Domain.Entities;
using Brasa.Domain.Enums;
using Brasa.Services.Common;
using Brasa.Services.DTOs;
using Brasa.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Brasa.Services.Implementations;

/// <summary>
/// Manages public guest review submission (Pending moderation) and approved review summaries.
/// </summary>
public sealed class ReviewService : IReviewService
{
    private readonly BrasaDbContext _db;
    private readonly IRequestValidator<SubmitReviewRequest> _validator;
    private readonly IAuditService _auditService;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new <see cref="ReviewService"/>.
    /// </summary>
    public ReviewService(
        BrasaDbContext db,
        IRequestValidator<SubmitReviewRequest> validator,
        IAuditService auditService,
        TimeProvider timeProvider)
    {
        _db = db;
        _validator = validator;
        _auditService = auditService;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task<Result<ReviewDto>> SubmitReviewAsync(
        SubmitReviewRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        ValidationSummary validation = await _validator.ValidateAsync(request, language, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<ReviewDto>.ValidationFailure(validation.ToDictionary(), validation.GetSummaryMessage(language));
        }

        string trimmedComment = request.Comment.Trim();
        DateOnly visitDate = request.VisitDate ?? DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);

        var review = new Review
        {
            AuthorName = request.AuthorName.Trim(),
            Rating = request.Rating,
            Comment = trimmedComment,
            CommentEn = language == Language.En ? trimmedComment : null,
            CommentAz = language == Language.Az ? trimmedComment : null,
            VisitDate = visitDate,
            Status = ReviewStatus.Pending,
            Language = language,
            IsFeatured = false,
            IsDeleted = false
        };

        _db.Reviews.Add(review);
        await _db.SaveChangesAsync(cancellationToken);

        await _auditService.LogAsync(
            action: "PublicReviewSubmitted",
            entityName: nameof(Review),
            entityId: review.Id.ToString(),
            details: new { review.AuthorName, review.Rating, review.VisitDate, language = language.ToString() },
            saveChanges: true,
            cancellationToken: cancellationToken);

        return Result<ReviewDto>.Success(new ReviewDto(
            review.Id,
            review.AuthorName,
            review.Rating,
            review.GetComment(language),
            review.VisitDate,
            review.Language,
            review.IsFeatured,
            review.CreatedAtUtc,
            Array.Empty<PublicReviewReplyDto>()));
    }

    /// <inheritdoc />
    public async Task<Result<PublicReviewsResponseDto>> GetPublicReviewsAsync(
        Language language,
        int? ratingFilter = null,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        int safePage = Math.Max(1, page);
        int safePageSize = Math.Clamp(pageSize, 1, 50);

        ReviewSummaryDto summary = await ComputeSummaryAsync(cancellationToken);

        IQueryable<Review> query = _db.Reviews
            .AsNoTracking()
            .Where(r => r.Status == ReviewStatus.Approved);

        if (ratingFilter is >= 1 and <= 5)
        {
            query = query.Where(r => r.Rating == ratingFilter.Value);
        }

        int filteredCount = await query.CountAsync(cancellationToken);

        List<Review> rows = await query
            .Include(r => r.Replies.Where(rr => rr.Status == ReviewStatus.Approved))
                .ThenInclude(rr => rr.AuthorUser)
            .OrderByDescending(r => r.IsFeatured)
            .ThenByDescending(r => r.VisitDate)
            .ThenByDescending(r => r.CreatedAtUtc)
            .Skip((safePage - 1) * safePageSize)
            .Take(safePageSize)
            .ToListAsync(cancellationToken);

        List<ReviewDto> items = rows
            .Select(r => new ReviewDto(
                r.Id,
                r.AuthorName,
                r.Rating,
                r.GetComment(language),
                r.VisitDate,
                r.Language,
                r.IsFeatured,
                r.CreatedAtUtc,
                r.Replies
                    .Where(rr => rr.Status == ReviewStatus.Approved && !rr.IsDeleted)
                    .OrderByDescending(rr => rr.IsOfficial)
                    .ThenBy(rr => rr.CreatedAtUtc)
                    .Select(rr => new PublicReviewReplyDto(
                        rr.Id,
                        rr.AuthorUser?.FullName ?? "BRASA Team",
                        rr.AuthorRole,
                        rr.IsOfficial,
                        rr.Body,
                        rr.CreatedAtUtc))
                    .ToList()))
            .ToList();

        return Result<PublicReviewsResponseDto>.Success(new PublicReviewsResponseDto(
            summary,
            safePage,
            safePageSize,
            filteredCount,
            items));
    }

    /// <inheritdoc />
    public async Task<Result<ReviewSummaryDto>> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        ReviewSummaryDto summary = await ComputeSummaryAsync(cancellationToken);
        return Result<ReviewSummaryDto>.Success(summary);
    }

    private async Task<ReviewSummaryDto> ComputeSummaryAsync(CancellationToken cancellationToken)
    {
        Dictionary<int, int> grouped = await _db.Reviews
            .AsNoTracking()
            .Where(r => r.Status == ReviewStatus.Approved)
            .GroupBy(r => r.Rating)
            .Select(g => new { Stars = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Stars, x => x.Count, cancellationToken);

        int totalCount = grouped.Values.Sum();
        int weightedSum = grouped.Sum(kvp => kvp.Key * kvp.Value);

        decimal average = totalCount == 0
            ? 0.0m
            : Math.Round((decimal)weightedSum / totalCount, 1, MidpointRounding.AwayFromZero);

        var buckets = new List<ReviewRatingBucketDto>(5);
        for (int stars = 5; stars >= 1; stars--)
        {
            int count = grouped.GetValueOrDefault(stars, 0);
            int percentage = totalCount == 0
                ? 0
                : (int)Math.Round(count * 100.0 / totalCount, MidpointRounding.AwayFromZero);

            buckets.Add(new ReviewRatingBucketDto(stars, count, percentage));
        }

        return new ReviewSummaryDto(average, totalCount, buckets);
    }
}
