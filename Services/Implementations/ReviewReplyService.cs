// File: Services/Implementations/ReviewReplyService.cs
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
/// Manages single-level replies beneath approved guest reviews with staff auto-approval,
/// configurable customer moderation (<c>ModerateCustomerReplies</c>), and ownership-aware soft deletion.
/// </summary>
public sealed class ReviewReplyService : IReviewReplyService
{
    private readonly BrasaDbContext _db;
    private readonly AppSettingsReader _settingsReader;
    private readonly IAuditService _auditService;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new <see cref="ReviewReplyService"/>.
    /// </summary>
    public ReviewReplyService(
        BrasaDbContext db,
        AppSettingsReader settingsReader,
        IAuditService auditService,
        TimeProvider timeProvider)
    {
        _db = db;
        _settingsReader = settingsReader;
        _auditService = auditService;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task<Result<ReviewReplyDto>> CreateReplyAsync(
        int authorUserId,
        string authorRole,
        int reviewId,
        CreateReviewReplyRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        string trimmedBody = request.Body?.Trim() ?? string.Empty;
        if (trimmedBody.Length is < 1 or > 500)
        {
            return Result<ReviewReplyDto>.ValidationFailure(
                nameof(request.Body),
                LocalizedText.Pick(
                    "Reply body must be between 1 and 500 characters.",
                    "Cavab mətni 1 ilə 500 simvol arasında olmalıdır.",
                    language));
        }

        Review? review = await _db.Reviews
            .FirstOrDefaultAsync(r => r.Id == reviewId, cancellationToken);

        if (review is null)
        {
            return Result<ReviewReplyDto>.NotFound(
                LocalizedText.Pick("Review was not found.", "Rəy tapılmadı.", language),
                "REVIEW_NOT_FOUND");
        }

        if (review.Status != ReviewStatus.Approved)
        {
            return Result<ReviewReplyDto>.ValidationFailure(
                nameof(reviewId),
                LocalizedText.Pick(
                    "Replies can only be posted on approved reviews.",
                    "Yalnız təsdiqlənmiş rəylərə cavab yazıla bilər.",
                    language),
                "REVIEW_NOT_APPROVED");
        }

        ApplicationUser? author = await _db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == authorUserId, cancellationToken);

        if (author is null || !author.IsActive)
        {
            return Result<ReviewReplyDto>.Unauthorized(
                LocalizedText.Pick("User account is inactive.", "İstifadəçi hesabı aktiv deyil.", language));
        }

        BrasaOperationalSettings settings = await _settingsReader.GetAsync(cancellationToken);
        bool isStaff = string.Equals(authorRole, UserRoleNames.Admin, StringComparison.OrdinalIgnoreCase)
            || string.Equals(authorRole, UserRoleNames.SuperAdmin, StringComparison.OrdinalIgnoreCase);

        string canonicalRole = isStaff
            ? (string.Equals(authorRole, UserRoleNames.SuperAdmin, StringComparison.OrdinalIgnoreCase)
                ? UserRoleNames.SuperAdmin
                : UserRoleNames.Admin)
            : UserRoleNames.Customer;

        ReviewStatus replyStatus = isStaff || !settings.ModerateCustomerReplies
            ? ReviewStatus.Approved
            : ReviewStatus.Pending;

        var reply = new ReviewReply
        {
            ReviewId = review.Id,
            AuthorUserId = authorUserId,
            AuthorRole = canonicalRole,
            IsOfficial = isStaff,
            Body = trimmedBody,
            Status = replyStatus,
            IsDeleted = false,
            CreatedAtUtc = _timeProvider.GetUtcNow().UtcDateTime
        };

        _db.ReviewReplies.Add(reply);
        await _db.SaveChangesAsync(cancellationToken);

        await _auditService.LogAsync(
            action: "ReviewReplyCreated",
            entityName: nameof(ReviewReply),
            entityId: reply.Id.ToString(CultureInfo.InvariantCulture),
            details: new { reviewId = review.Id, reply.IsOfficial, status = reply.Status.ToString() },
            saveChanges: true,
            cancellationToken: cancellationToken);

        return Result<ReviewReplyDto>.Success(MapReply(reply, author.FullName));
    }

    /// <inheritdoc />
    public async Task<Result> DeleteReplyAsync(
        int callerUserId,
        string callerRole,
        int replyId,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ReviewReply? reply = await _db.ReviewReplies
            .Include(rr => rr.Review)
            .FirstOrDefaultAsync(rr => rr.Id == replyId, cancellationToken);

        if (reply is null)
        {
            return Result.NotFound(
                LocalizedText.Pick("Review reply was not found.", "Rəy cavabı tapılmadı.", language),
                "REVIEW_REPLY_NOT_FOUND");
        }

        bool isStaff = string.Equals(callerRole, UserRoleNames.Admin, StringComparison.OrdinalIgnoreCase)
            || string.Equals(callerRole, UserRoleNames.SuperAdmin, StringComparison.OrdinalIgnoreCase);

        bool isReplyAuthor = reply.AuthorUserId == callerUserId;
        bool isParentReviewOwner = reply.Review?.CustomerUserId == callerUserId;

        if (!isStaff && !isReplyAuthor && !isParentReviewOwner)
        {
            return Result.Failure(
                LocalizedText.Pick(
                    "You can only delete your own replies or replies under your own review.",
                    "Yalnız öz cavablarınızı və ya öz rəyiniz altındakı cavabları silə bilərsiniz.",
                    language),
                ErrorKind.Forbidden,
                "FORBIDDEN_REPLY_DELETE");
        }

        reply.IsDeleted = true;

        await _auditService.LogAsync(
            action: "ReviewReplyDeleted",
            entityName: nameof(ReviewReply),
            entityId: reply.Id.ToString(CultureInfo.InvariantCulture),
            details: new { reply.ReviewId, byStaff = isStaff, byParentOwner = isParentReviewOwner && !isReplyAuthor },
            saveChanges: false,
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<ReviewReplyDto>>> GetMyRepliesAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        List<ReviewReply> rows = await _db.ReviewReplies
            .AsNoTracking()
            .Include(rr => rr.AuthorUser)
            .Where(rr => rr.AuthorUserId == userId)
            .OrderByDescending(rr => rr.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        IReadOnlyList<ReviewReplyDto> dtos = rows
            .Select(rr => MapReply(rr, rr.AuthorUser?.FullName ?? "BRASA Guest"))
            .ToList();

        return Result<IReadOnlyList<ReviewReplyDto>>.Success(dtos);
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<ReviewReplyDto>>> GetRepliesForMyReviewAsync(
        int userId,
        int reviewId,
        Language language,
        CancellationToken cancellationToken = default)
    {
        Review? review = await _db.Reviews
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == reviewId, cancellationToken);

        if (review is null)
        {
            return Result<IReadOnlyList<ReviewReplyDto>>.NotFound(
                LocalizedText.Pick("Review was not found.", "Rəy tapılmadı.", language),
                "REVIEW_NOT_FOUND");
        }

        if (review.CustomerUserId != userId)
        {
            return Result<IReadOnlyList<ReviewReplyDto>>.Failure(
                LocalizedText.Pick(
                    "You can only view unmoderated replies on your own reviews.",
                    "Yalnız öz rəylərinizə yazılmış moderasiya cavablarına baxa bilərsiniz.",
                    language),
                ErrorKind.Forbidden,
                "FORBIDDEN_REVIEW_ACCESS");
        }

        List<ReviewReply> rows = await _db.ReviewReplies
            .AsNoTracking()
            .Include(rr => rr.AuthorUser)
            .Where(rr => rr.ReviewId == reviewId)
            .OrderByDescending(rr => rr.IsOfficial)
            .ThenBy(rr => rr.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        IReadOnlyList<ReviewReplyDto> dtos = rows
            .Select(rr => MapReply(rr, rr.AuthorUser?.FullName ?? "BRASA Guest"))
            .ToList();

        return Result<IReadOnlyList<ReviewReplyDto>>.Success(dtos);
    }

    internal static ReviewReplyDto MapReply(ReviewReply reply, string authorName) =>
        new(
            Id: reply.Id,
            ReviewId: reply.ReviewId,
            AuthorUserId: reply.AuthorUserId,
            AuthorName: authorName,
            AuthorRole: reply.AuthorRole,
            IsOfficial: reply.IsOfficial,
            Body: reply.Body,
            Status: reply.Status,
            CreatedAtUtc: reply.CreatedAtUtc);
}
