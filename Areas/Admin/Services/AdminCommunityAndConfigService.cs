// File: Areas/Admin/Services/AdminCommunityAndConfigService.cs
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Areas.Admin.Models;
using Brasa.Data;
using Brasa.Domain.Entities;
using Brasa.Domain.Enums;
using Brasa.Services.Common;
using Brasa.Services.DTOs;
using Brasa.Services.Interfaces;
using Brasa.Services.Validators;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Brasa.Areas.Admin.Services;

/// <summary>
/// Implements Admin review moderation, contact inbox, newsletter CSV export, gift cards,
/// AppSettings editor, and RestaurantInfo CMS editor with structured audit logging.
/// </summary>
public sealed class AdminCommunityAndConfigService : IAdminCommunityAndConfigService
{
    private readonly BrasaDbContext _db;
    private readonly IReviewService _reviewService;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IAuditService _auditService;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<AdminCommunityAndConfigService> _logger;

    /// <summary>
    /// Initializes a new <see cref="AdminCommunityAndConfigService"/>.
    /// </summary>
    public AdminCommunityAndConfigService(
        BrasaDbContext db,
        IReviewService reviewService,
        IHttpContextAccessor httpContextAccessor,
        IAuditService auditService,
        TimeProvider timeProvider,
        ILogger<AdminCommunityAndConfigService> logger)
    {
        _db = db;
        _reviewService = reviewService;
        _httpContextAccessor = httpContextAccessor;
        _auditService = auditService;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    // ---------- Reviews Moderation ----------

    /// <inheritdoc />
    public async Task<AdminReviewsViewModel> GetReviewsAsync(
        ReviewStatus? status,
        string? search,
        bool showDeleted,
        int page = 1,
        int pageSize = 15,
        CancellationToken cancellationToken = default)
    {
        int safePage = Math.Max(1, page);
        int safePageSize = Math.Clamp(pageSize, 5, 50);

        Result<ReviewSummaryDto> summaryResult = await _reviewService.GetSummaryAsync(cancellationToken);
        int pendingCount = await _db.Reviews
            .AsNoTracking()
            .CountAsync(r => r.Status == ReviewStatus.Pending, cancellationToken);

        IQueryable<Review> query = showDeleted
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
                (r.CommentEn != null && r.CommentEn.Contains(term)) ||
                (r.CommentAz != null && r.CommentAz.Contains(term)));
        }

        int totalCount = await query.CountAsync(cancellationToken);
        List<Review> rows = await query
            .OrderBy(r => r.IsDeleted)
            .ThenByDescending(r => r.Status == ReviewStatus.Pending)
            .ThenByDescending(r => r.CreatedAtUtc)
            .Skip((safePage - 1) * safePageSize)
            .Take(safePageSize)
            .ToListAsync(cancellationToken);

        return new AdminReviewsViewModel
        {
            Status = status,
            Search = search,
            ShowDeleted = showDeleted,
            PendingCount = pendingCount,
            Summary = summaryResult.Value ?? new ReviewSummaryDto(0m, 0, Array.Empty<ReviewRatingBucketDto>()),
            Reviews = new PagedResult<AdminReviewRow>
            {
                Page = safePage,
                PageSize = safePageSize,
                TotalCount = totalCount,
                Items = rows.Select(r => new AdminReviewRow(
                    r.Id,
                    r.AuthorName,
                    r.Rating,
                    r.Comment,
                    r.CommentEn,
                    r.CommentAz,
                    r.VisitDate,
                    r.Status,
                    r.Language,
                    r.IsFeatured,
                    r.ModerationNote,
                    r.IsDeleted,
                    r.CreatedAtUtc)).ToList()
            }
        };
    }

    /// <inheritdoc />
    public async Task<Result> ModerateReviewAsync(
        int id,
        ReviewStatus status,
        string? moderationNote,
        string actor,
        CancellationToken cancellationToken = default)
    {
        Review? review = await _db.Reviews.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        if (review is null)
        {
            return Result.NotFound("Review not found.");
        }

        ReviewStatus previous = review.Status;
        review.Status = status;
        if (moderationNote is not null)
        {
            review.ModerationNote = string.IsNullOrWhiteSpace(moderationNote) ? null : moderationNote.Trim();
        }

        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "ADMIN_AUDIT Actor={Actor} Action=ReviewModerated EntityId={Id} From={From} To={To}",
            actor, review.Id, previous, status);

        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result<bool>> ToggleReviewFeaturedAsync(
        int id,
        string actor,
        CancellationToken cancellationToken = default)
    {
        Review? review = await _db.Reviews.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        if (review is null)
        {
            return Result<bool>.NotFound("Review not found.");
        }

        review.IsFeatured = !review.IsFeatured;
        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "ADMIN_AUDIT Actor={Actor} Action=ReviewFeaturedToggled EntityId={Id} IsFeatured={IsFeatured}",
            actor, review.Id, review.IsFeatured);

        return Result<bool>.Success(review.IsFeatured);
    }

    /// <inheritdoc />
    public async Task<Result> SetReviewDeletedAsync(
        int id,
        bool isDeleted,
        string actor,
        CancellationToken cancellationToken = default)
    {
        Review? review = await _db.Reviews
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

        if (review is null)
        {
            return Result.NotFound("Review not found.");
        }

        review.IsDeleted = isDeleted;
        if (!isDeleted)
        {
            review.DeletedAtUtc = null;
        }

        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "ADMIN_AUDIT Actor={Actor} Action={Action} EntityId={Id}",
            actor, isDeleted ? "ReviewSoftDeleted" : "ReviewRestored", review.Id);

        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result<int>> BulkModerateReviewsAsync(
        int[] selectedIds,
        string bulkAction,
        string actor,
        CancellationToken cancellationToken = default)
    {
        if (selectedIds is null || selectedIds.Length == 0)
        {
            return Result<int>.Failure("Select at least one review to apply a bulk action.", ErrorKind.Validation);
        }

        string normalizedAction = bulkAction?.Trim().ToLowerInvariant() ?? string.Empty;
        if (normalizedAction is not ("approve" or "reject" or "delete"))
        {
            return Result<int>.Failure("Unsupported bulk action.", ErrorKind.Validation);
        }

        int[] distinctIds = selectedIds.Distinct().ToArray();
        List<Review> targets = await _db.Reviews
            .Where(r => distinctIds.Contains(r.Id))
            .ToListAsync(cancellationToken);

        foreach (Review rev in targets)
        {
            switch (normalizedAction)
            {
                case "approve":
                    rev.Status = ReviewStatus.Approved;
                    break;
                case "reject":
                    rev.Status = ReviewStatus.Rejected;
                    break;
                case "delete":
                    rev.IsDeleted = true;
                    break;
            }
        }

        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "ADMIN_AUDIT Actor={Actor} Action=ReviewsBulk{BulkAction} Count={Count} Ids={Ids}",
            actor, normalizedAction, targets.Count, string.Join(",", targets.Select(t => t.Id)));

        return Result<int>.Success(targets.Count);
    }

    // ---------- Contact Inbox ----------

    /// <inheritdoc />
    public async Task<AdminContactInboxViewModel> GetMessagesAsync(
        bool? unreadOnly,
        string? search,
        int page = 1,
        int pageSize = 15,
        CancellationToken cancellationToken = default)
    {
        int safePage = Math.Max(1, page);
        int safePageSize = Math.Clamp(pageSize, 5, 50);

        int unreadCount = await _db.ContactMessages
            .AsNoTracking()
            .CountAsync(m => !m.IsRead, cancellationToken);

        IQueryable<ContactMessage> query = _db.ContactMessages.AsNoTracking();
        if (unreadOnly == true)
        {
            query = query.Where(m => !m.IsRead);
        }
        else if (unreadOnly == false)
        {
            query = query.Where(m => m.IsRead);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim();
            query = query.Where(m =>
                m.Name.Contains(term) ||
                m.Contact.Contains(term) ||
                m.Subject.Contains(term) ||
                m.Message.Contains(term));
        }

        int totalCount = await query.CountAsync(cancellationToken);
        List<ContactMessage> rows = await query
            .OrderBy(m => m.IsRead)
            .ThenByDescending(m => m.CreatedAtUtc)
            .Skip((safePage - 1) * safePageSize)
            .Take(safePageSize)
            .ToListAsync(cancellationToken);

        return new AdminContactInboxViewModel
        {
            UnreadOnly = unreadOnly,
            Search = search,
            UnreadCount = unreadCount,
            Messages = new PagedResult<AdminContactMessageRow>
            {
                Page = safePage,
                PageSize = safePageSize,
                TotalCount = totalCount,
                Items = rows.Select(m => new AdminContactMessageRow(
                    m.Id,
                    m.Name,
                    m.Contact,
                    m.Subject,
                    m.Message,
                    m.IsRead,
                    m.ReadAtUtc,
                    m.Language,
                    m.CreatedAtUtc,
                    BuildReplyHref(m.Contact, m.Subject))).ToList()
            }
        };
    }

    /// <inheritdoc />
    public async Task<Result> SetMessageReadAsync(
        int id,
        bool isRead,
        string actor,
        CancellationToken cancellationToken = default)
    {
        ContactMessage? message = await _db.ContactMessages.FirstOrDefaultAsync(m => m.Id == id, cancellationToken);
        if (message is null)
        {
            return Result.NotFound("Contact message not found.");
        }

        message.IsRead = isRead;
        message.ReadAtUtc = isRead ? _timeProvider.GetUtcNow().UtcDateTime : null;
        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "ADMIN_AUDIT Actor={Actor} Action={Action} EntityId={Id}",
            actor, isRead ? "ContactMarkedRead" : "ContactMarkedUnread", message.Id);

        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result> DeleteMessageAsync(
        int id,
        string actor,
        CancellationToken cancellationToken = default)
    {
        ContactMessage? message = await _db.ContactMessages.FirstOrDefaultAsync(m => m.Id == id, cancellationToken);
        if (message is null)
        {
            return Result.NotFound("Contact message not found.");
        }

        _db.ContactMessages.Remove(message);
        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "ADMIN_AUDIT Actor={Actor} Action=ContactDeleted EntityId={Id} Subject={Subject}",
            actor, id, message.Subject);

        return Result.Success();
    }

    // ---------- Newsletter ----------

    /// <inheritdoc />
    public async Task<AdminNewsletterViewModel> GetSubscribersAsync(
        string? search,
        Language? language,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        int safePage = Math.Max(1, page);
        int safePageSize = Math.Clamp(pageSize, 5, 100);

        int activeCount = await _db.NewsletterSubscribers
            .AsNoTracking()
            .CountAsync(s => s.IsActive, cancellationToken);

        IQueryable<NewsletterSubscriber> query = BuildSubscriberQuery(search, language);

        int totalCount = await query.CountAsync(cancellationToken);
        List<NewsletterSubscriber> rows = await query
            .OrderByDescending(s => s.SubscribedAtUtc)
            .Skip((safePage - 1) * safePageSize)
            .Take(safePageSize)
            .ToListAsync(cancellationToken);

        return new AdminNewsletterViewModel
        {
            Search = search,
            Language = language,
            ActiveCount = activeCount,
            Subscribers = new PagedResult<AdminNewsletterRow>
            {
                Page = safePage,
                PageSize = safePageSize,
                TotalCount = totalCount,
                Items = rows.Select(s => new AdminNewsletterRow(
                    s.Id,
                    s.Email,
                    s.Language,
                    s.HasFirstVisitFreeDessert,
                    s.FreeDessertRedeemed,
                    s.FreeDessertCode,
                    s.IsActive,
                    s.SubscribedAtUtc)).ToList()
            }
        };
    }

    /// <inheritdoc />
    public async Task<Result<bool>> ToggleDessertRedeemedAsync(
        int id,
        string actor,
        CancellationToken cancellationToken = default)
    {
        NewsletterSubscriber? sub = await _db.NewsletterSubscribers.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (sub is null)
        {
            return Result<bool>.NotFound("Subscriber not found.");
        }

        sub.FreeDessertRedeemed = !sub.FreeDessertRedeemed;
        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "ADMIN_AUDIT Actor={Actor} Action=SubscriberDessertToggled EntityId={Id} Redeemed={Redeemed}",
            actor, sub.Id, sub.FreeDessertRedeemed);

        return Result<bool>.Success(sub.FreeDessertRedeemed);
    }

    /// <inheritdoc />
    public async Task<byte[]> ExportSubscribersCsvAsync(
        string? search,
        Language? language,
        CancellationToken cancellationToken = default)
    {
        List<NewsletterSubscriber> rows = await BuildSubscriberQuery(search, language)
            .OrderByDescending(s => s.SubscribedAtUtc)
            .ToListAsync(cancellationToken);

        string[] headers =
        {
            "Id",
            "Email",
            "Language",
            "HasFirstVisitFreeDessert",
            "FreeDessertRedeemed",
            "FreeDessertCode",
            "IsActive",
            "SubscribedAtUtc"
        };

        IEnumerable<IReadOnlyList<string?>> csvRows = rows.Select(s => new string?[]
        {
            s.Id.ToString(CultureInfo.InvariantCulture),
            s.Email,
            s.Language.ToString(),
            s.HasFirstVisitFreeDessert ? "true" : "false",
            s.FreeDessertRedeemed ? "true" : "false",
            s.FreeDessertCode ?? string.Empty,
            s.IsActive ? "true" : "false",
            s.SubscribedAtUtc.ToString("O", CultureInfo.InvariantCulture)
        });

        await _auditService.LogAsync(
            "AdminNewsletterCsvExported",
            nameof(NewsletterSubscriber),
            null,
            new { count = rows.Count, search, language },
            saveChanges: true,
            cancellationToken);

        return CsvExportHelper.BuildUtf8BomCsv(headers, csvRows);
    }

    // ---------- Gift Cards ----------

    /// <inheritdoc />
    public async Task<AdminGiftCardsViewModel> GetGiftCardsAsync(
        GiftCardStatus? status,
        string? search,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        int safePage = Math.Max(1, page);
        int safePageSize = Math.Clamp(pageSize, 5, 100);

        IQueryable<GiftCard> query = _db.GiftCards
            .AsNoTracking()
            .Include(g => g.Order);

        if (status.HasValue)
        {
            query = query.Where(g => g.Status == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim();
            query = query.Where(g =>
                g.Code.Contains(term) ||
                (g.RecipientName != null && g.RecipientName.Contains(term)) ||
                (g.RecipientEmail != null && g.RecipientEmail.Contains(term)) ||
                (g.Order != null && g.Order.OrderNumber.Contains(term)));
        }

        int totalCount = await query.CountAsync(cancellationToken);
        List<GiftCard> rows = await query
            .OrderByDescending(g => g.CreatedAtUtc)
            .Skip((safePage - 1) * safePageSize)
            .Take(safePageSize)
            .ToListAsync(cancellationToken);

        return new AdminGiftCardsViewModel
        {
            Status = status,
            Search = search,
            GiftCards = new PagedResult<AdminGiftCardRow>
            {
                Page = safePage,
                PageSize = safePageSize,
                TotalCount = totalCount,
                Items = rows.Select(g => new AdminGiftCardRow(
                    g.Id,
                    g.Code,
                    g.Order?.OrderNumber,
                    g.InitialAmountUsd,
                    g.InitialAmountAzn,
                    g.RemainingBalanceUsd,
                    g.RemainingBalanceAzn,
                    g.Status,
                    g.RecipientName,
                    g.RecipientEmail,
                    g.SenderName,
                    g.RedeemedAtUtc,
                    g.ExpiresAtUtc,
                    g.CreatedAtUtc)).ToList()
            }
        };
    }

    /// <inheritdoc />
    public async Task<Result> UpdateGiftCardStatusAsync(
        int id,
        GiftCardStatus status,
        string actor,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(status))
        {
            return Result.Failure("Invalid gift card status.", ErrorKind.Validation);
        }

        GiftCard? card = await _db.GiftCards.FirstOrDefaultAsync(g => g.Id == id, cancellationToken);
        if (card is null)
        {
            return Result.NotFound("Gift card not found.");
        }

        GiftCardStatus previous = card.Status;
        card.Status = status;
        if (status == GiftCardStatus.Redeemed)
        {
            card.RemainingBalanceUsd = 0m;
            card.RemainingBalanceAzn = 0m;
            card.RedeemedAtUtc = _timeProvider.GetUtcNow().UtcDateTime;
        }
        else if (status == GiftCardStatus.Active)
        {
            card.RedeemedAtUtc = null;
            if (card.RemainingBalanceUsd == 0m && card.RemainingBalanceAzn == 0m)
            {
                card.RemainingBalanceUsd = card.InitialAmountUsd;
                card.RemainingBalanceAzn = card.InitialAmountAzn;
            }
        }

        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "ADMIN_AUDIT Actor={Actor} Action=GiftCardStatusUpdated EntityId={Id} Code={Code} From={From} To={To}",
            actor, card.Id, card.Code, previous, status);

        return Result.Success();
    }

    // ---------- Settings & RestaurantInfo ----------

    /// <inheritdoc />
    public async Task<AdminAppSettingsViewModel> GetSettingsAsync(CancellationToken cancellationToken = default)
    {
        bool isSuperAdmin = IsCallerSuperAdmin();
        List<AppSetting> settings = await _db.AppSettings
            .AsNoTracking()
            .OrderBy(s => s.Id)
            .ToListAsync(cancellationToken);

        return new AdminAppSettingsViewModel
        {
            Settings = settings
                .Where(s => isSuperAdmin || !AdminAppSettingValidationRules.CriticalSystemKeys.Contains(s.Key))
                .Select(s => new AdminAppSettingItemModel
                {
                    Id = s.Id,
                    Key = s.Key,
                    ValueType = s.ValueType,
                    Value = s.Value,
                    DescriptionEn = s.DescriptionEn,
                    DescriptionAz = s.DescriptionAz
                }).ToList()
        };
    }

    /// <inheritdoc />
    public async Task<Result> SaveSettingsAsync(
        AdminAppSettingsViewModel model,
        string actor,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(model);

        bool isSuperAdmin = IsCallerSuperAdmin();
        List<AppSetting> entities = await _db.AppSettings.ToListAsync(cancellationToken);
        Dictionary<int, AppSetting> byId = entities.ToDictionary(s => s.Id);
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        var updatedKeys = new List<string>();

        for (int i = 0; i < model.Settings.Count; i++)
        {
            AdminAppSettingItemModel item = model.Settings[i];
            if (!byId.TryGetValue(item.Id, out AppSetting? entity))
            {
                continue;
            }

            if (!isSuperAdmin && AdminAppSettingValidationRules.CriticalSystemKeys.Contains(entity.Key))
            {
                return Result.Failure(
                    $"Critical system setting '{entity.Key}' can only be modified by SuperAdmin.",
                    ErrorKind.Forbidden,
                    "CRITICAL_SETTING_SUPERADMIN_ONLY");
            }

            string trimmed = item.Value?.Trim() ?? string.Empty;
            if (!AdminAppSettingValidationRules.TryValidateTypedValue(entity, trimmed, Language.En, out string? errorMessage) ||
                !ValidateTypedSettingValue(entity, trimmed, out errorMessage))
            {
                errors[$"Settings[{i}].Value"] = new[] { errorMessage! };
                continue;
            }

            if (!string.Equals(entity.Value, trimmed, StringComparison.Ordinal))
            {
                _logger.LogInformation(
                    "ADMIN_AUDIT Actor={Actor} Action=AppSettingUpdated Key={Key} OldValue={Old} NewValue={New}",
                    actor, entity.Key, entity.Value, trimmed);
                entity.Value = trimmed;
                updatedKeys.Add(entity.Key);
            }
        }

        if (errors.Count > 0)
        {
            return Result.ValidationFailure(errors, "One or more setting values have invalid format.");
        }

        if (updatedKeys.Count > 0)
        {
            await _auditService.LogAsync(
                "AdminMvcSettingsUpdated",
                nameof(AppSetting),
                null,
                new { actor, updatedKeys },
                saveChanges: false,
                cancellationToken);
        }

        await _db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    private bool IsCallerSuperAdmin() =>
        _httpContextAccessor.HttpContext?.User?.IsInRole(UserRoleNames.SuperAdmin) == true;

    /// <inheritdoc />
    public async Task<AdminRestaurantInfoEditViewModel> GetRestaurantInfoAsync(CancellationToken cancellationToken = default)
    {
        RestaurantInfo? info = await _db.RestaurantInfos
            .AsNoTracking()
            .OrderBy(r => r.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (info is null)
        {
            return new AdminRestaurantInfoEditViewModel
            {
                OpeningTime = new TimeSpan(12, 0, 0),
                KitchenClosingTime = new TimeSpan(23, 0, 0),
                ClosingTime = new TimeSpan(23, 59, 0),
                MapZoom = 15
            };
        }

        return new AdminRestaurantInfoEditViewModel
        {
            Id = info.Id,
            BrandName = info.BrandName,
            AddressEn = info.AddressEn,
            AddressAz = info.AddressAz,
            Phone = info.Phone,
            Email = info.Email,
            WorkingHoursEn = info.WorkingHoursEn,
            WorkingHoursAz = info.WorkingHoursAz,
            OpeningTime = info.OpeningTime,
            KitchenClosingTime = info.KitchenClosingTime,
            ClosingTime = info.ClosingTime,
            Latitude = info.Latitude,
            Longitude = info.Longitude,
            MapZoom = info.MapZoom,
            InstagramUrl = info.InstagramUrl,
            TaglineEn = info.TaglineEn,
            TaglineAz = info.TaglineAz
        };
    }

    /// <inheritdoc />
    public async Task<Result> SaveRestaurantInfoAsync(
        AdminRestaurantInfoEditViewModel model,
        string actor,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(model);

        RestaurantInfo? info = await _db.RestaurantInfos
            .OrderBy(r => r.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (info is null)
        {
            info = new RestaurantInfo();
            _db.RestaurantInfos.Add(info);
        }

        info.BrandName = model.BrandName.Trim();
        info.AddressEn = model.AddressEn.Trim();
        info.AddressAz = model.AddressAz.Trim();
        info.Phone = model.Phone.Trim();
        info.Email = model.Email.Trim();
        info.WorkingHoursEn = model.WorkingHoursEn.Trim();
        info.WorkingHoursAz = model.WorkingHoursAz.Trim();
        info.OpeningTime = model.OpeningTime;
        info.KitchenClosingTime = model.KitchenClosingTime;
        info.ClosingTime = model.ClosingTime;
        info.Latitude = model.Latitude;
        info.Longitude = model.Longitude;
        info.MapZoom = model.MapZoom;
        info.InstagramUrl = string.IsNullOrWhiteSpace(model.InstagramUrl) ? null : model.InstagramUrl.Trim();
        info.TaglineEn = string.IsNullOrWhiteSpace(model.TaglineEn) ? null : model.TaglineEn.Trim();
        info.TaglineAz = string.IsNullOrWhiteSpace(model.TaglineAz) ? null : model.TaglineAz.Trim();

        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("ADMIN_AUDIT Actor={Actor} Action=RestaurantInfoUpdated EntityId={Id}", actor, info.Id);
        return Result.Success();
    }

    private IQueryable<NewsletterSubscriber> BuildSubscriberQuery(string? search, Language? language)
    {
        IQueryable<NewsletterSubscriber> query = _db.NewsletterSubscribers.AsNoTracking();

        if (language.HasValue)
        {
            query = query.Where(s => s.Language == language.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim();
            query = query.Where(s =>
                s.Email.Contains(term) ||
                (s.FreeDessertCode != null && s.FreeDessertCode.Contains(term)));
        }

        return query;
    }

    private static string? BuildReplyHref(string contact, string subject)
    {
        if (string.IsNullOrWhiteSpace(contact))
        {
            return null;
        }

        string trimmed = contact.Trim();
        if (trimmed.Contains('@', StringComparison.Ordinal))
        {
            string mailSubject = Uri.EscapeDataString($"Re: {subject}");
            return $"mailto:{trimmed}?subject={mailSubject}";
        }

        return $"tel:{trimmed.Replace(" ", string.Empty, StringComparison.Ordinal)}";
    }

    private static bool ValidateTypedSettingValue(AppSetting entity, string value, out string? error)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            error = $"Value for '{entity.Key}' cannot be empty.";
            return false;
        }

        switch (entity.ValueType.Trim().ToLowerInvariant())
        {
            case "decimal":
                if (!decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal decVal) || decVal < 0m)
                {
                    error = $"'{entity.Key}' must be a non-negative decimal number.";
                    return false;
                }
                break;

            case "int":
                if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int intVal) || intVal < 0)
                {
                    error = $"'{entity.Key}' must be a non-negative integer.";
                    return false;
                }
                break;

            case "bool":
                if (!bool.TryParse(value, out _))
                {
                    error = $"'{entity.Key}' must be 'true' or 'false'.";
                    return false;
                }
                break;
        }

        if (string.Equals(entity.Key, "TipOptions", StringComparison.OrdinalIgnoreCase))
        {
            string[] parts = value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (parts.Length == 0 || parts.Any(p => !int.TryParse(p, NumberStyles.Integer, CultureInfo.InvariantCulture, out int pct) || pct < 0 || pct > 100))
            {
                error = "'TipOptions' must be a comma-separated list of integer percentages (e.g. 0,10,15).";
                return false;
            }
        }

        error = null;
        return true;
    }
}
