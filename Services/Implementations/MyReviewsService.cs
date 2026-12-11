// File: Services/Implementations/MyReviewsService.cs
using System;
using System.Collections.Generic;
using System.Globalization;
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
/// Manages authenticated customer reviews (10-1000 characters, 24h cooldown per review,
/// Pending re-moderation on edits, and soft deletion).
/// </summary>
public sealed class MyReviewsService : IMyReviewsService
{
    private readonly BrasaDbContext _db;
    private readonly IAuditService _auditService;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new <see cref="MyReviewsService"/>.
    /// </summary>
    public MyReviewsService(
        BrasaDbContext db,
        IAuditService auditService,
        TimeProvider timeProvider)
    {
        _db = db;
        _auditService = auditService;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task<Result<MyReviewDto>> CreateAsync(
        int userId,
        UpsertMyReviewRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        Result? inputError = ValidateReviewInput(request, language);
        if (inputError is not null)
        {
            return Result<MyReviewDto>.ValidationFailure(inputError.ValidationErrors, inputError.ErrorMessage!);
        }

        DateTime utcNow = _timeProvider.GetUtcNow().UtcDateTime;
        DateTime cutoffUtc = utcNow.AddHours(-24);

        bool withinCooldown = await _db.Reviews
            .IgnoreQueryFilters()
            .AnyAsync(r => r.CustomerUserId == userId && r.CreatedAtUtc >= cutoffUtc, cancellationToken);

        if (withinCooldown)
        {
            return Result<MyReviewDto>.Conflict(
                LocalizedText.Pick(
                    "You can submit one review every 24 hours.",
                    "Hər 24 saatdan bir yalnız bir rəy göndərə bilərsiniz.",
                    language),
                "REVIEW_COOLDOWN_24H");
        }

        ApplicationUser? user = await _db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user is null)
        {
            return Result<MyReviewDto>.NotFound(
                LocalizedText.Pick("Customer account was not found.", "Müştəri hesabı tapılmadı.", language),
                "USER_NOT_FOUND");
        }

        string trimmedComment = request.Comment.Trim();
        DateOnly visitDate = request.VisitDate ?? DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);

        var review = new Review
        {
            AuthorName = user.FullName,
            Rating = request.Rating,
            Comment = trimmedComment,
            CommentEn = language == Language.En ? trimmedComment : null,
            CommentAz = language == Language.Az ? trimmedComment : null,
            VisitDate = visitDate,
            Status = ReviewStatus.Pending,
            Language = language,
            IsFeatured = false,
            CustomerUserId = user.Id,
            IsDeleted = false
        };

        _db.Reviews.Add(review);
        await _db.SaveChangesAsync(cancellationToken);

        await _auditService.LogAsync(
            action: "CustomerReviewCreated",
            entityName: nameof(Review),
            entityId: review.Id.ToString(CultureInfo.InvariantCulture),
            details: new { review.Rating, review.VisitDate, status = review.Status.ToString() },
            saveChanges: true,
            cancellationToken: cancellationToken);

        return Result<MyReviewDto>.Success(MapMyReview(review, language));
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<MyReviewDto>>> ListAsync(
        int userId,
        Language language,
        CancellationToken cancellationToken = default)
    {
        List<Review> rows = await _db.Reviews
            .AsNoTracking()
            .Include(r => r.Replies)
                .ThenInclude(rr => rr.AuthorUser)
            .Where(r => r.CustomerUserId == userId)
            .OrderByDescending(r => r.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        IReadOnlyList<MyReviewDto> dtos = rows
            .Select(r => MapMyReview(r, language))
            .ToList();

        return Result<IReadOnlyList<MyReviewDto>>.Success(dtos);
    }

    /// <inheritdoc />
    public async Task<Result<MyReviewDto>> UpdateAsync(
        int userId,
        int reviewId,
        UpsertMyReviewRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        Result? inputError = ValidateReviewInput(request, language);
        if (inputError is not null)
        {
            return Result<MyReviewDto>.ValidationFailure(inputError.ValidationErrors, inputError.ErrorMessage!);
        }

        Review? review = await _db.Reviews
            .Include(r => r.Replies)
                .ThenInclude(rr => rr.AuthorUser)
            .FirstOrDefaultAsync(r => r.Id == reviewId, cancellationToken);

        if (review is null)
        {
            return Result<MyReviewDto>.NotFound(
                LocalizedText.Pick("Review was not found.", "Rəy tapılmadı.", language),
                "REVIEW_NOT_FOUND");
        }

        if (review.CustomerUserId != userId)
        {
            return Result<MyReviewDto>.Failure(
                LocalizedText.Pick(
                    "You can only edit your own reviews.",
                    "Yalnız öz rəylərinizi redaktə edə bilərsiniz.",
                    language),
                ErrorKind.Forbidden,
                "FORBIDDEN_REVIEW_EDIT");
        }

        DateTime utcNow = _timeProvider.GetUtcNow().UtcDateTime;
        string trimmed = request.Comment.Trim();

        review.Rating = request.Rating;
        review.Comment = trimmed;
        if (language == Language.Az)
        {
            review.CommentAz = trimmed;
        }
        else
        {
            review.CommentEn = trimmed;
        }

        if (request.VisitDate.HasValue)
        {
            review.VisitDate = request.VisitDate.Value;
        }

        review.Language = language;
        review.Status = ReviewStatus.Pending;
        review.EditedAtUtc = utcNow;

        await _auditService.LogAsync(
            action: "CustomerReviewUpdated",
            entityName: nameof(Review),
            entityId: review.Id.ToString(CultureInfo.InvariantCulture),
            details: new { review.Rating, review.VisitDate, resetToPending = true },
            saveChanges: false,
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        return Result<MyReviewDto>.Success(MapMyReview(review, language));
    }

    /// <inheritdoc />
    public async Task<Result> DeleteAsync(
        int userId,
        int reviewId,
        Language language,
        CancellationToken cancellationToken = default)
    {
        Review? review = await _db.Reviews
            .FirstOrDefaultAsync(r => r.Id == reviewId, cancellationToken);

        if (review is null)
        {
            return Result.NotFound(
                LocalizedText.Pick("Review was not found.", "Rəy tapılmadı.", language),
                "REVIEW_NOT_FOUND");
        }

        if (review.CustomerUserId != userId)
        {
            return Result.Failure(
                LocalizedText.Pick(
                    "You can only delete your own reviews.",
                    "Yalnız öz rəylərinizi silə bilərsiniz.",
                    language),
                ErrorKind.Forbidden,
                "FORBIDDEN_REVIEW_DELETE");
        }

        review.IsDeleted = true;
        review.DeletedAtUtc = _timeProvider.GetUtcNow().UtcDateTime;

        await _auditService.LogAsync(
            action: "CustomerReviewDeleted",
            entityName: nameof(Review),
            entityId: review.Id.ToString(CultureInfo.InvariantCulture),
            details: new { review.Id },
            saveChanges: false,
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    private Result? ValidateReviewInput(UpsertMyReviewRequest request, Language language)
    {
        if (request.Rating is < 1 or > 5)
        {
            return Result<MyReviewDto>.ValidationFailure(
                nameof(request.Rating),
                LocalizedText.Pick(
                    "Rating must be between 1 and 5 stars.",
                    "Qiymətləndirmə 1 ilə 5 ulduz arasında olmalıdır.",
                    language));
        }

        string trimmed = request.Comment?.Trim() ?? string.Empty;
        if (trimmed.Length is < 10 or > 1000)
        {
            return Result<MyReviewDto>.ValidationFailure(
                nameof(request.Comment),
                LocalizedText.Pick(
                    "Review comment must be between 10 and 1000 characters.",
                    "Rəy mətni 10 ilə 1000 simvol arasında olmalıdır.",
                    language));
        }

        if (request.VisitDate.HasValue &&
            request.VisitDate.Value > DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime))
        {
            return Result<MyReviewDto>.ValidationFailure(
                nameof(request.VisitDate),
                LocalizedText.Pick(
                    "Visit date cannot be in the future.",
                    "Ziyarət tarixi gələcəkdə ola bilməz.",
                    language));
        }

        return null;
    }

    private static MyReviewDto MapMyReview(Review review, Language language)
    {
        IReadOnlyList<ReviewReplyDto> replies = review.Replies
            .Where(rr => !rr.IsDeleted)
            .OrderByDescending(rr => rr.IsOfficial)
            .ThenBy(rr => rr.CreatedAtUtc)
            .Select(rr => ReviewReplyService.MapReply(rr, rr.AuthorUser?.FullName ?? "BRASA Guest"))
            .ToList();

        return new MyReviewDto(
            Id: review.Id,
            AuthorName: review.AuthorName,
            Rating: review.Rating,
            Comment: review.GetComment(language),
            VisitDate: review.VisitDate,
            Status: review.Status,
            Language: review.Language,
            IsFeatured: review.IsFeatured,
            AdminNote: review.AdminNote,
            CreatedAtUtc: review.CreatedAtUtc,
            EditedAtUtc: review.EditedAtUtc,
            Replies: replies);
    }
}
