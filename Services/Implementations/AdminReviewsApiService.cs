// File: Services/Implementations/AdminReviewsApiService.cs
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
/// Admin review and reply moderation service powering <c>/api/admin/reviews/**</c>.
/// </summary>
public sealed class AdminReviewsApiService : IAdminReviewsApiService
{
    private readonly BrasaDbContext _db;
    private readonly IRequestValidator<BulkReviewModerationRequest> _bulkValidator;
    private readonly IReviewReplyService _replyService;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditService _auditService;
    private readonly ILocalizationService _localization;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new <see cref="AdminReviewsApiService"/>.
    /// </summary>
    public AdminReviewsApiService(
        BrasaDbContext db,
        IRequestValidator<BulkReviewModerationRequest> bulkValidator,
        IReviewReplyService replyService,
        ICurrentUser currentUser,
        IAuditService auditService,
        ILocalizationService localization,
        TimeProvider timeProvider)
    {
        _db = db;
        _bulkValidator = bulkValidator;
        _replyService = replyService;
        _currentUser = currentUser;
        _auditService = auditService;
        _localization = localization;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task<Result<PagedResult<AdminApiReviewDto>>> ListAsync(
        ReviewStatus? status,
        string? search,
        bool includeDeleted,
        int page,
        int pageSize,
        Language language,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Review> query = includeDeleted
            ? _db.Reviews.IgnoreQueryFilters().AsNoTracking()
            : _db.Reviews.AsNoTracking();

        if (status.HasValue)
        {
            query = query.Where(r => r.Status == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim();
            query = query.Where(r =>
                r.AuthorName.Contains(term) ||
                r.Comment.Contains(term) ||
                (r.AdminNote != null && r.AdminNote.Contains(term)));
        }

        query = query
            .OrderBy(r => r.Status == ReviewStatus.Pending ? 0 : 1)
            .ThenByDescending(r => r.CreatedAtUtc);

        PagedResult<Review> pagedEntities = await query.ToPagedResultAsync(
            page,
            pageSize,
            r => r,
            maxPageSize: 100,
            cancellationToken: cancellationToken);

        List<int> pageIds = pagedEntities.Items.Select(r => r.Id).ToList();

        IQueryable<ReviewReply> replyQuery = includeDeleted
            ? _db.ReviewReplies.IgnoreQueryFilters().AsNoTracking()
            : _db.ReviewReplies.AsNoTracking();

        List<ReviewReply> replies = pageIds.Count == 0
            ? new List<ReviewReply>()
            : await replyQuery
                .Include(rr => rr.AuthorUser)
                .Where(rr => pageIds.Contains(rr.ReviewId) && (includeDeleted || !rr.IsDeleted))
                .OrderByDescending(rr => rr.IsOfficial)
                .ThenBy(rr => rr.CreatedAtUtc)
                .ToListAsync(cancellationToken);

        Dictionary<int, List<ReviewReplyDto>> replyLookup = replies
            .GroupBy(rr => rr.ReviewId)
            .ToDictionary(g => g.Key, g => g.Select(MapReply).ToList());

        List<AdminApiReviewDto> items = pagedEntities.Items
            .Select(r => MapReview(
                r,
                language,
                replyLookup.TryGetValue(r.Id, out List<ReviewReplyDto>? list)
                    ? list
                    : Array.Empty<ReviewReplyDto>()))
            .ToList();

        return Result<PagedResult<AdminApiReviewDto>>.Success(
            new PagedResult<AdminApiReviewDto>
            {
                Items = items,
                TotalCount = pagedEntities.TotalCount,
                Page = pagedEntities.Page,
                PageSize = pagedEntities.PageSize
            });
    }

    /// <inheritdoc />
    public async Task<Result<AdminApiReviewDto>> ModerateAsync(
        int id,
        ReviewStatus targetStatus,
        string? note,
        Language language,
        CancellationToken cancellationToken = default)
    {
        if (targetStatus is not (ReviewStatus.Approved or ReviewStatus.Rejected))
        {
            return Result<AdminApiReviewDto>.ValidationFailure(
                nameof(targetStatus),
                LocalizedText.Pick(
                    "Moderation target status must be Approved or Rejected.",
                    "Moderasiya statusu Təsdiqlənmiş və ya Rədd edilmiş olmalıdır.",
                    language));
        }

        Review? review = await _db.Reviews
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

        if (review is null)
        {
            return Result<AdminApiReviewDto>.NotFound(
                LocalizedText.Pick($"Review #{id} was not found.", $"#{id} nömrəli rəy tapılmadı.", language),
                "REVIEW_NOT_FOUND");
        }

        ReviewStatus previousStatus = review.Status;
        review.Status = targetStatus;
        if (!string.IsNullOrWhiteSpace(note))
        {
            review.ModerationNote = note.Trim();
        }
        else if (targetStatus == ReviewStatus.Approved && note is not null)
        {
            review.ModerationNote = null;
        }

        string action = targetStatus == ReviewStatus.Approved
            ? "AdminReviewApproved"
            : "AdminReviewRejected";

        await _auditService.LogAsync(
            action,
            "Review",
            review.Id.ToString(),
            new { previousStatus, newStatus = targetStatus, note = review.ModerationNote },
            saveChanges: false,
            cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);

        IReadOnlyList<ReviewReplyDto> replies = await LoadRepliesForReviewAsync(review.Id, cancellationToken);
        return Result<AdminApiReviewDto>.Success(MapReview(review, language, replies));
    }

    /// <inheritdoc />
    public async Task<Result> SoftDeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        Review? review = await _db.Reviews.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        if (review is null)
        {
            return Result.NotFound(
                LocalizedText.Pick($"Review #{id} was not found.", $"#{id} nömrəli rəy tapılmadı.", _localization.GetCurrentLanguage()),
                "REVIEW_NOT_FOUND");
        }

        review.IsDeleted = true;
        review.DeletedAtUtc = _timeProvider.GetUtcNow().UtcDateTime;

        await _auditService.LogAsync(
            "AdminReviewDeleted",
            "Review",
            review.Id.ToString(),
            new { review.AuthorName, review.Rating },
            saveChanges: false,
            cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result<int>> BulkModerateAsync(
        BulkReviewModerationRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        ValidationSummary validation = await _bulkValidator.ValidateAsync(request, language, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<int>.ValidationFailure(validation.ToDictionary(), validation.GetSummaryMessage(language));
        }

        List<int> ids = request.Ids.Where(id => id > 0).Distinct().ToList();
        List<Review> targets = await _db.Reviews
            .Where(r => ids.Contains(r.Id))
            .ToListAsync(cancellationToken);

        if (targets.Count == 0)
        {
            return Result<int>.NotFound(
                LocalizedText.Pick("No matching active reviews were found.", "Uyğun aktiv rəy tapılmadı.", language),
                "REVIEWS_NOT_FOUND");
        }

        string normalizedAction = request.Action.Trim().ToLowerInvariant();
        string? note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        DateTime utcNow = _timeProvider.GetUtcNow().UtcDateTime;

        foreach (Review review in targets)
        {
            switch (normalizedAction)
            {
                case "approve":
                    review.Status = ReviewStatus.Approved;
                    if (!string.IsNullOrWhiteSpace(note))
                    {
                        review.ModerationNote = note;
                    }
                    break;
                case "reject":
                    review.Status = ReviewStatus.Rejected;
                    if (!string.IsNullOrWhiteSpace(note))
                    {
                        review.ModerationNote = note;
                    }
                    break;
                case "delete":
                    review.IsDeleted = true;
                    review.DeletedAtUtc = utcNow;
                    break;
            }
        }

        await _auditService.LogAsync(
            "AdminReviewsBulkModerated",
            "Review",
            null,
            new { action = normalizedAction, count = targets.Count, ids = targets.Select(t => t.Id).ToArray() },
            saveChanges: false,
            cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        return Result<int>.Success(targets.Count);
    }

    /// <inheritdoc />
    public async Task<Result<AdminApiReviewDto>> UpdateAdminNoteAsync(
        int id,
        UpdateReviewAdminNoteRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        Review? review = await _db.Reviews.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        if (review is null)
        {
            return Result<AdminApiReviewDto>.NotFound(
                LocalizedText.Pick($"Review #{id} was not found.", $"#{id} nömrəli rəy tapılmadı.", language),
                "REVIEW_NOT_FOUND");
        }

        review.AdminNote = string.IsNullOrWhiteSpace(request.AdminNote)
            ? null
            : request.AdminNote.Trim();

        await _auditService.LogAsync(
            "AdminReviewNoteUpdated",
            "Review",
            review.Id.ToString(),
            new { hasNote = review.AdminNote is not null },
            saveChanges: false,
            cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);

        IReadOnlyList<ReviewReplyDto> replies = await LoadRepliesForReviewAsync(review.Id, cancellationToken);
        return Result<AdminApiReviewDto>.Success(MapReview(review, language, replies));
    }

    /// <inheritdoc />
    public async Task<Result<PagedResult<AdminApiReviewReplyDto>>> GetPendingRepliesAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        IQueryable<ReviewReply> query = _db.ReviewReplies
            .AsNoTracking()
            .Include(rr => rr.AuthorUser)
            .Include(rr => rr.Review)
            .Where(rr => rr.Status == ReviewStatus.Pending)
            .OrderBy(rr => rr.CreatedAtUtc);

        PagedResult<AdminApiReviewReplyDto> paged = await query.ToPagedResultAsync(
            page,
            pageSize,
            rr => new AdminApiReviewReplyDto(
                rr.Id,
                rr.ReviewId,
                rr.Review != null ? rr.Review.AuthorName : "Guest",
                rr.Review != null ? TruncateExcerpt(rr.Review.Comment, 100) : string.Empty,
                rr.AuthorUserId,
                rr.AuthorUser != null ? rr.AuthorUser.FullName : "Member",
                rr.AuthorRole,
                rr.IsOfficial,
                rr.Body,
                rr.Status,
                rr.CreatedAtUtc),
            maxPageSize: 100,
            cancellationToken: cancellationToken);

        return Result<PagedResult<AdminApiReviewReplyDto>>.Success(paged);
    }

    /// <inheritdoc />
    public async Task<Result<ReviewReplyDto>> ModerateReplyAsync(
        int replyId,
        ReviewStatus targetStatus,
        CancellationToken cancellationToken = default)
    {
        Language language = _localization.GetCurrentLanguage();
        if (targetStatus is not (ReviewStatus.Approved or ReviewStatus.Rejected))
        {
            return Result<ReviewReplyDto>.ValidationFailure(
                nameof(targetStatus),
                LocalizedText.Pick(
                    "Reply moderation status must be Approved or Rejected.",
                    "Cavab moderasiya statusu Təsdiqlənmiş və ya Rədd edilmiş olmalıdır.",
                    language));
        }

        ReviewReply? reply = await _db.ReviewReplies
            .Include(rr => rr.AuthorUser)
            .FirstOrDefaultAsync(rr => rr.Id == replyId, cancellationToken);

        if (reply is null)
        {
            return Result<ReviewReplyDto>.NotFound(
                LocalizedText.Pick($"Reply #{replyId} was not found.", $"#{replyId} nömrəli cavab tapılmadı.", language),
                "REPLY_NOT_FOUND");
        }

        ReviewStatus previousStatus = reply.Status;
        reply.Status = targetStatus;

        string action = targetStatus == ReviewStatus.Approved
            ? "AdminReviewReplyApproved"
            : "AdminReviewReplyRejected";

        await _auditService.LogAsync(
            action,
            "ReviewReply",
            reply.Id.ToString(),
            new { reply.ReviewId, previousStatus, newStatus = targetStatus },
            saveChanges: false,
            cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        return Result<ReviewReplyDto>.Success(MapReply(reply));
    }

    /// <inheritdoc />
    public async Task<Result> SoftDeleteReplyAsync(int replyId, CancellationToken cancellationToken = default)
    {
        ReviewReply? reply = await _db.ReviewReplies
            .FirstOrDefaultAsync(rr => rr.Id == replyId, cancellationToken);

        if (reply is null)
        {
            return Result.NotFound(
                LocalizedText.Pick($"Reply #{replyId} was not found.", $"#{replyId} nömrəli cavab tapılmadı.", _localization.GetCurrentLanguage()),
                "REPLY_NOT_FOUND");
        }

        reply.IsDeleted = true;

        await _auditService.LogAsync(
            "AdminReviewReplyDeleted",
            "ReviewReply",
            reply.Id.ToString(),
            new { reply.ReviewId, reply.AuthorUserId },
            saveChanges: false,
            cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    /// <inheritdoc />
    public Task<Result<ReviewReplyDto>> PostOfficialReplyAsync(
        int reviewId,
        CreateReviewReplyRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        if (_currentUser.UserId is not int userId)
        {
            return Task.FromResult(Result<ReviewReplyDto>.Unauthorized(
                LocalizedText.Pick("Authentication is required.", "Autentifikasiya tələb olunur.", language)));
        }

        string role = string.IsNullOrWhiteSpace(_currentUser.Role) ? UserRoleNames.Admin : _currentUser.Role!;
        return _replyService.CreateReplyAsync(userId, role, reviewId, request, language, cancellationToken);
    }

    private async Task<IReadOnlyList<ReviewReplyDto>> LoadRepliesForReviewAsync(
        int reviewId,
        CancellationToken cancellationToken)
    {
        List<ReviewReply> rows = await _db.ReviewReplies
            .AsNoTracking()
            .Include(rr => rr.AuthorUser)
            .Where(rr => rr.ReviewId == reviewId)
            .OrderByDescending(rr => rr.IsOfficial)
            .ThenBy(rr => rr.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return rows.Select(MapReply).ToList();
    }

    private static AdminApiReviewDto MapReview(
        Review r,
        Language language,
        IReadOnlyList<ReviewReplyDto> replies) =>
        new(
            r.Id,
            r.AuthorName,
            r.CustomerUserId,
            r.Rating,
            r.GetComment(language),
            r.CommentEn,
            r.CommentAz,
            r.VisitDate,
            r.Status,
            r.Language,
            r.IsFeatured,
            r.ModerationNote,
            r.AdminNote,
            r.IsDeleted,
            r.CreatedAtUtc,
            r.EditedAtUtc,
            replies);

    private static ReviewReplyDto MapReply(ReviewReply rr) =>
        new(
            rr.Id,
            rr.ReviewId,
            rr.AuthorUserId,
            rr.AuthorUser?.FullName ?? "BRASA Team",
            rr.AuthorRole,
            rr.IsOfficial,
            rr.Body,
            rr.Status,
            rr.CreatedAtUtc);

    private static string TruncateExcerpt(string text, int maxLength) =>
        text.Length <= maxLength ? text : string.Concat(text.AsSpan(0, maxLength - 3), "...");
}
