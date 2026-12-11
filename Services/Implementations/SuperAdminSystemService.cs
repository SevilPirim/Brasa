// File: Services/Implementations/SuperAdminSystemService.cs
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
using Brasa.Services.Validators;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace Brasa.Services.Implementations;

/// <summary>
/// SuperAdmin full system configuration (including critical operational keys &amp; read-only Swagger runtime flag),
/// maintenance routines, and permanent hard-delete operations bypassing global soft-delete filters.
/// </summary>
public sealed class SuperAdminSystemService : ISuperAdminSystemService
{
    private const string ReadOnlySwaggerKey = "Swagger:Enabled";

    private readonly BrasaDbContext _db;
    private readonly IConfiguration _configuration;
    private readonly IHostEnvironment _hostEnvironment;
    private readonly IAuditService _auditService;
    private readonly ILocalizationService _localization;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new <see cref="SuperAdminSystemService"/>.
    /// </summary>
    public SuperAdminSystemService(
        BrasaDbContext db,
        IConfiguration configuration,
        IHostEnvironment hostEnvironment,
        IAuditService auditService,
        ILocalizationService localization,
        TimeProvider timeProvider)
    {
        _db = db;
        _configuration = configuration;
        _hostEnvironment = hostEnvironment;
        _auditService = auditService;
        _localization = localization;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task<Result<SuperAdminSystemSettingsResponse>> GetAllSettingsAsync(
        CancellationToken cancellationToken = default)
    {
        List<AdminAppSettingDto> settings = await _db.AppSettings
            .AsNoTracking()
            .OrderBy(s => s.Key)
            .Select(s => new AdminAppSettingDto(
                s.Id,
                s.Key,
                s.Value,
                s.ValueType,
                s.DescriptionEn ?? string.Empty,
                s.DescriptionAz ?? string.Empty))
            .ToListAsync(cancellationToken);

        return Result<SuperAdminSystemSettingsResponse>.Success(BuildSettingsEnvelope(settings));
    }

    /// <inheritdoc />
    public async Task<Result<SuperAdminSystemSettingsResponse>> UpdateSettingsAsync(
        UpdateAdminSettingsRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.Settings is null || request.Settings.Count == 0)
        {
            return Result<SuperAdminSystemSettingsResponse>.ValidationFailure(
                new Dictionary<string, string[]>
                {
                    [nameof(request.Settings)] = new[]
                    {
                        LocalizedText.Pick(
                            "Provide at least one setting entry to update.",
                            "Yeniləmək üçün ən azı bir parametr daxil edin.",
                            language)
                    }
                },
                "No settings supplied.");
        }

        if (request.Settings.Any(s => string.Equals(s.Key?.Trim(), ReadOnlySwaggerKey, StringComparison.OrdinalIgnoreCase)))
        {
            return Result<SuperAdminSystemSettingsResponse>.ValidationFailure(
                ReadOnlySwaggerKey,
                LocalizedText.Pick(
                    "Swagger:Enabled is read-only runtime configuration controlled by environment settings.",
                    "Swagger:Enabled yalnız mühit konfiqurasiyasından oxunan dəyişdirilməz parametrdir.",
                    language),
                "READ_ONLY_CONFIGURATION");
        }

        List<AppSetting> existing = await _db.AppSettings.ToListAsync(cancellationToken);
        Dictionary<string, AppSetting> byKey = existing.ToDictionary(s => s.Key, StringComparer.OrdinalIgnoreCase);

        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        var updatedKeys = new List<string>();

        foreach (UpdateAppSettingEntry entry in request.Settings)
        {
            string key = entry.Key?.Trim() ?? string.Empty;
            if (!byKey.TryGetValue(key, out AppSetting? entity))
            {
                errors[key] = new[]
                {
                    LocalizedText.Pick($"Setting key '{key}' does not exist.", $"'{key}' parametri mövcud deyil.", language)
                };
                continue;
            }

            string value = entry.Value?.Trim() ?? string.Empty;
            if (!AdminAppSettingValidationRules.TryValidateTypedValue(entity, value, language, out string? error))
            {
                errors[key] = new[] { error! };
                continue;
            }

            entity.Value = value;
            updatedKeys.Add(entity.Key);
        }

        if (errors.Count > 0)
        {
            return Result<SuperAdminSystemSettingsResponse>.ValidationFailure(
                errors,
                LocalizedText.Pick("One or more settings failed validation.", "Bir və ya bir neçə parametr yoxlamadan keçmədi.", language));
        }

        await _auditService.LogAsync(
            "SuperAdminSystemSettingsUpdated",
            nameof(AppSetting),
            null,
            new { updatedKeys },
            saveChanges: false,
            cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        return await GetAllSettingsAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<RecalculateRatingsResponse>> RecalculateRatingsAsync(
        CancellationToken cancellationToken = default)
    {
        List<int> ratings = await _db.Reviews
            .AsNoTracking()
            .Where(r => r.Status == ReviewStatus.Approved)
            .Select(r => r.Rating)
            .ToListAsync(cancellationToken);

        int total = ratings.Count;
        decimal average = total > 0
            ? decimal.Round((decimal)ratings.Average(), 2, MidpointRounding.AwayFromZero)
            : 0m;

        var buckets = new List<ReviewRatingBucketDto>(5);
        for (int star = 5; star >= 1; star--)
        {
            int count = ratings.Count(x => x == star);
            int percentage = total > 0 ? (int)Math.Round(count * 100.0 / total, MidpointRounding.AwayFromZero) : 0;
            buckets.Add(new ReviewRatingBucketDto(star, count, percentage));
        }

        DateTime utcNow = _timeProvider.GetUtcNow().UtcDateTime;

        await _auditService.LogAsync(
            "SuperAdminRatingsRecalculated",
            nameof(Review),
            null,
            new { approvedReviewCount = total, averageRating = average },
            saveChanges: true,
            cancellationToken);

        return Result<RecalculateRatingsResponse>.Success(
            new RecalculateRatingsResponse(total, average, buckets, utcNow));
    }

    /// <inheritdoc />
    public async Task<Result<PurgeSoftDeletedResponse>> PurgeSoftDeletedAsync(
        int olderThanDays,
        Language language,
        CancellationToken cancellationToken = default)
    {
        if (olderThanDays is < 0 or > 3650)
        {
            return Result<PurgeSoftDeletedResponse>.ValidationFailure(
                new Dictionary<string, string[]>
                {
                    [nameof(olderThanDays)] = new[]
                    {
                        LocalizedText.Pick(
                            "olderThanDays must be between 0 and 3650.",
                            "olderThanDays 0 ilə 3650 arasında olmalıdır.",
                            language)
                    }
                },
                LocalizedText.Pick("Invalid olderThanDays parameter.", "Yanlış olderThanDays parametri.", language));
        }

        DateTime utcNow = _timeProvider.GetUtcNow().UtcDateTime;
        DateTime cutoffUtc = utcNow.AddDays(-olderThanDays);

        IExecutionStrategy strategy = _db.Database.CreateExecutionStrategy();
        PurgeSoftDeletedResponse response = await strategy.ExecuteAsync(async () =>
        {
            await using IDbContextTransaction tx = await _db.Database.BeginTransactionAsync(cancellationToken);

            // 1. Purge soft-deleted standalone replies older than cutoff.
            List<ReviewReply> expiredReplies = await _db.ReviewReplies
                .IgnoreQueryFilters()
                .Where(rr => rr.IsDeleted && rr.CreatedAtUtc <= cutoffUtc)
                .ToListAsync(cancellationToken);

            if (expiredReplies.Count > 0)
            {
                _db.ReviewReplies.RemoveRange(expiredReplies);
            }

            // 2. Purge soft-deleted reviews older than cutoff (replies cascade cleanly).
            List<Review> expiredReviews = await _db.Reviews
                .IgnoreQueryFilters()
                .Where(r => r.IsDeleted && (r.DeletedAtUtc ?? r.UpdatedAtUtc) <= cutoffUtc)
                .ToListAsync(cancellationToken);

            if (expiredReviews.Count > 0)
            {
                _db.Reviews.RemoveRange(expiredReviews);
            }

            // 3. Purge soft-deleted menu items older than cutoff (removing any stale cart references cleanly).
            List<MenuItem> expiredItems = await _db.MenuItems
                .IgnoreQueryFilters()
                .Where(m => m.IsDeleted && (m.DeletedAtUtc ?? m.UpdatedAtUtc) <= cutoffUtc)
                .ToListAsync(cancellationToken);

            int skippedItems = 0;
            if (expiredItems.Count > 0)
            {
                List<int> itemIds = expiredItems.Select(m => m.Id).ToList();

                List<CartItem> staleCartItems = await _db.CartItems
                    .Where(ci => ci.MenuItemId.HasValue && itemIds.Contains(ci.MenuItemId.Value))
                    .ToListAsync(cancellationToken);

                if (staleCartItems.Count > 0)
                {
                    _db.CartItems.RemoveRange(staleCartItems);
                    await _db.SaveChangesAsync(cancellationToken);
                }

                // Clear tracked or persisted OrderItem MenuItemId FKs cleanly (OrderItems keep immutable snapshot names/prices).
                await _db.OrderItems
                    .Where(oi => oi.MenuItemId.HasValue && itemIds.Contains(oi.MenuItemId.Value))
                    .ExecuteUpdateAsync(s => s.SetProperty(oi => oi.MenuItemId, (int?)null), cancellationToken);

                _db.MenuItems.RemoveRange(expiredItems);
            }

            await _db.SaveChangesAsync(cancellationToken);

            await _auditService.LogAsync(
                "SuperAdminSoftDeletedPurged",
                "Maintenance",
                null,
                new
                {
                    olderThanDays,
                    cutoffUtc,
                    purgedReviewReplies = expiredReplies.Count,
                    purgedReviews = expiredReviews.Count,
                    purgedMenuItems = expiredItems.Count,
                    skippedMenuItems = skippedItems
                },
                saveChanges: true,
                cancellationToken);

            await tx.CommitAsync(cancellationToken);

            return new PurgeSoftDeletedResponse(
                olderThanDays,
                cutoffUtc,
                expiredReplies.Count,
                expiredReviews.Count,
                expiredItems.Count,
                skippedItems);
        });

        return Result<PurgeSoftDeletedResponse>.Success(response);
    }

    /// <inheritdoc />
    public async Task<Result<ExpireGiftCardsResponse>> ExpireGiftCardsAsync(
        CancellationToken cancellationToken = default)
    {
        DateTime utcNow = _timeProvider.GetUtcNow().UtcDateTime;

        List<GiftCard> overdueCards = await _db.GiftCards
            .Where(g => g.Status == GiftCardStatus.Active &&
                        g.ExpiresAtUtc.HasValue &&
                        g.ExpiresAtUtc.Value <= utcNow)
            .ToListAsync(cancellationToken);

        List<string> expiredCodes = new List<string>(overdueCards.Count);
        foreach (GiftCard card in overdueCards)
        {
            card.Status = GiftCardStatus.Expired;
            expiredCodes.Add(card.Code);
        }

        await _auditService.LogAsync(
            "SuperAdminGiftCardsExpired",
            nameof(GiftCard),
            null,
            new { expiredCount = overdueCards.Count, expiredCodes },
            saveChanges: false,
            cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);

        return Result<ExpireGiftCardsResponse>.Success(
            new ExpireGiftCardsResponse(overdueCards.Count, expiredCodes, utcNow));
    }

    /// <inheritdoc />
    public async Task<Result<HardDeleteResponse>> HardDeleteReviewAsync(
        int reviewId,
        CancellationToken cancellationToken = default)
    {
        Review? review = await _db.Reviews
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(r => r.Id == reviewId, cancellationToken);

        if (review is null)
        {
            return Result<HardDeleteResponse>.NotFound(
                LocalizedText.Pick($"Review #{reviewId} was not found.", $"#{reviewId} nömrəli rəy tapılmadı.", _localization.GetCurrentLanguage()),
                "REVIEW_NOT_FOUND");
        }

        int childRepliesCount = await _db.ReviewReplies
            .IgnoreQueryFilters()
            .CountAsync(rr => rr.ReviewId == reviewId, cancellationToken);

        _db.Reviews.Remove(review);

        await _auditService.LogAsync(
            "SuperAdminReviewHardDeleted",
            nameof(Review),
            reviewId.ToString(),
            new { review.AuthorName, review.Rating, relatedRepliesDeleted = childRepliesCount },
            saveChanges: false,
            cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        return Result<HardDeleteResponse>.Success(new HardDeleteResponse(nameof(Review), reviewId, childRepliesCount));
    }

    /// <inheritdoc />
    public async Task<Result<HardDeleteResponse>> HardDeleteMenuItemAsync(
        int menuItemId,
        CancellationToken cancellationToken = default)
    {
        MenuItem? item = await _db.MenuItems
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(m => m.Id == menuItemId, cancellationToken);

        if (item is null)
        {
            return Result<HardDeleteResponse>.NotFound(
                LocalizedText.Pick($"Menu item #{menuItemId} was not found.", $"#{menuItemId} menyu məhsulu tapılmadı.", _localization.GetCurrentLanguage()),
                "MENU_ITEM_NOT_FOUND");
        }

        IExecutionStrategy strategy = _db.Database.CreateExecutionStrategy();
        HardDeleteResponse response = await strategy.ExecuteAsync(async () =>
        {
            await using IDbContextTransaction tx = await _db.Database.BeginTransactionAsync(cancellationToken);

            // CartItems.MenuItemId uses Restrict; remove referencing cart items first (CartItemOptions cascade).
            List<CartItem> referencingCartItems = await _db.CartItems
                .Where(ci => ci.MenuItemId == menuItemId)
                .ToListAsync(cancellationToken);

            if (referencingCartItems.Count > 0)
            {
                _db.CartItems.RemoveRange(referencingCartItems);
                await _db.SaveChangesAsync(cancellationToken);
            }

            // Preserve historical OrderItem snapshots by unlinking MenuItemId cleanly.
            int unlinkedOrderLines = await _db.OrderItems
                .Where(oi => oi.MenuItemId == menuItemId)
                .ExecuteUpdateAsync(s => s.SetProperty(oi => oi.MenuItemId, (int?)null), cancellationToken);

            int optionLinksCount = await _db.MenuItemOptionLinks
                .IgnoreQueryFilters()
                .CountAsync(l => l.MenuItemId == menuItemId, cancellationToken);

            _db.MenuItems.Remove(item);
            await _db.SaveChangesAsync(cancellationToken);

            int totalCleaned = referencingCartItems.Count + unlinkedOrderLines + optionLinksCount;

            await _auditService.LogAsync(
                "SuperAdminMenuItemHardDeleted",
                nameof(MenuItem),
                menuItemId.ToString(),
                new
                {
                    item.Slug,
                    item.NameEn,
                    cartItemsRemoved = referencingCartItems.Count,
                    orderItemsUnlinked = unlinkedOrderLines,
                    optionLinksRemoved = optionLinksCount
                },
                saveChanges: true,
                cancellationToken);

            await tx.CommitAsync(cancellationToken);
            return new HardDeleteResponse(nameof(MenuItem), menuItemId, totalCleaned);
        });

        return Result<HardDeleteResponse>.Success(response);
    }

    private SuperAdminSystemSettingsResponse BuildSettingsEnvelope(IReadOnlyList<AdminAppSettingDto> settings)
    {
        bool? configured = _configuration.GetValue<bool?>(ReadOnlySwaggerKey);
        bool swaggerEnabled = configured ?? _hostEnvironment.IsDevelopment();
        string source = configured.HasValue
            ? "Configuration('Swagger:Enabled') (read-only)"
            : "HostEnvironment.IsDevelopment() default (read-only)";

        return new SuperAdminSystemSettingsResponse(
            settings,
            swaggerEnabled,
            _hostEnvironment.EnvironmentName,
            source);
    }
}
