// File: Services/Implementations/AdminContentAndConfigApiService.cs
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

namespace Brasa.Services.Implementations;

/// <summary>
/// Admin service managing About CMS, restaurant venue configuration, gift card status updates,
/// and non-critical operational <c>AppSettings</c> (blocking critical SuperAdmin-only settings).
/// </summary>
public sealed class AdminContentAndConfigApiService : IAdminContentAndConfigApiService
{
    private readonly BrasaDbContext _db;
    private readonly IRequestValidator<UpdateAboutSectionApiRequest> _aboutValidator;
    private readonly IRequestValidator<RestaurantInfoApiModel> _restaurantInfoValidator;
    private readonly IAuditService _auditService;
    private readonly ILocalizationService _localization;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new <see cref="AdminContentAndConfigApiService"/>.
    /// </summary>
    public AdminContentAndConfigApiService(
        BrasaDbContext db,
        IRequestValidator<UpdateAboutSectionApiRequest> aboutValidator,
        IRequestValidator<RestaurantInfoApiModel> restaurantInfoValidator,
        IAuditService auditService,
        ILocalizationService localization,
        TimeProvider timeProvider)
    {
        _db = db;
        _aboutValidator = aboutValidator;
        _restaurantInfoValidator = restaurantInfoValidator;
        _auditService = auditService;
        _localization = localization;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task<Result<AdminAboutApiDto>> GetAboutAsync(CancellationToken cancellationToken = default)
    {
        AboutSection? section = await _db.AboutSections
            .AsNoTracking()
            .Include(a => a.Stats)
            .OrderBy(a => a.Id)
            .FirstOrDefaultAsync(cancellationToken);

        return section is null
            ? Result<AdminAboutApiDto>.NotFound(
                LocalizedText.Pick(
                    "About section content has not been seeded yet.",
                    "Haqqımızda bölməsinin məzmunu hələ əlavə edilməyib.",
                    _localization.GetCurrentLanguage()),
                "ABOUT_NOT_FOUND")
            : Result<AdminAboutApiDto>.Success(MapAbout(section));
    }

    /// <inheritdoc />
    public async Task<Result<AdminAboutApiDto>> UpdateAboutAsync(
        UpdateAboutSectionApiRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        ValidationSummary validation = await _aboutValidator.ValidateAsync(request, language, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<AdminAboutApiDto>.ValidationFailure(validation.ToDictionary(), validation.GetSummaryMessage(language));
        }

        AboutSection? section = await _db.AboutSections
            .Include(a => a.Stats)
            .OrderBy(a => a.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (section is null)
        {
            return Result<AdminAboutApiDto>.NotFound(
                LocalizedText.Pick("About section was not found.", "Haqqımızda bölməsi tapılmadı.", language),
                "ABOUT_NOT_FOUND");
        }

        section.TitleEn = request.TitleEn.Trim();
        section.TitleAz = request.TitleAz.Trim();
        section.SubtitleEn = TrimOrNull(request.SubtitleEn);
        section.SubtitleAz = TrimOrNull(request.SubtitleAz);
        section.StoryParagraph1En = request.StoryParagraph1En.Trim();
        section.StoryParagraph1Az = request.StoryParagraph1Az.Trim();
        section.StoryParagraph2En = request.StoryParagraph2En.Trim();
        section.StoryParagraph2Az = request.StoryParagraph2Az.Trim();
        section.StoryParagraph3En = request.StoryParagraph3En.Trim();
        section.StoryParagraph3Az = request.StoryParagraph3Az.Trim();
        section.PhilosophyEn = request.PhilosophyEn.Trim();
        section.PhilosophyAz = request.PhilosophyAz.Trim();
        section.ChefName = request.ChefName.Trim();
        section.ChefRoleEn = request.ChefRoleEn.Trim();
        section.ChefRoleAz = request.ChefRoleAz.Trim();
        section.ChefQuoteEn = request.ChefQuoteEn.Trim();
        section.ChefQuoteAz = request.ChefQuoteAz.Trim();
        section.PrimaryImageUrl = request.PrimaryImageUrl.Trim();
        section.SecondaryImageUrl = TrimOrNull(request.SecondaryImageUrl);
        section.ChefImageUrl = TrimOrNull(request.ChefImageUrl);

        await _auditService.LogAsync(
            "AdminAboutUpdated",
            "AboutSection",
            section.Id.ToString(),
            new { section.TitleEn, section.ChefName },
            saveChanges: false,
            cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        return Result<AdminAboutApiDto>.Success(MapAbout(section));
    }

    /// <inheritdoc />
    public async Task<Result<AdminAboutStatDto>> AddStatAsync(
        SaveAboutStatApiRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.SortOrder is < 0 or > 100)
        {
            return Result<AdminAboutStatDto>.ValidationFailure(
                nameof(request.SortOrder),
                LocalizedText.Pick("SortOrder must be between 0 and 100.", "SortOrder 0 ilə 100 arasında olmalıdır.", language));
        }

        AboutSection? section = await _db.AboutSections
            .Include(a => a.Stats)
            .OrderBy(a => a.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (section is null)
        {
            return Result<AdminAboutStatDto>.NotFound(
                LocalizedText.Pick("About section was not found.", "Haqqımızda bölməsi tapılmadı.", language),
                "ABOUT_NOT_FOUND");
        }

        int nextSort = request.SortOrder > 0
            ? request.SortOrder
            : (section.Stats.Count > 0 ? section.Stats.Max(s => s.SortOrder) + 1 : 1);

        var stat = new AboutStat
        {
            AboutSectionId = section.Id,
            Value = request.Value.Trim(),
            LabelEn = request.LabelEn.Trim(),
            LabelAz = request.LabelAz.Trim(),
            UnitEn = TrimOrNull(request.UnitEn),
            UnitAz = TrimOrNull(request.UnitAz),
            SortOrder = nextSort
        };

        _db.AboutStats.Add(stat);
        await _db.SaveChangesAsync(cancellationToken);

        await _auditService.LogAsync(
            "AdminAboutStatAdded",
            "AboutStat",
            stat.Id.ToString(),
            new { stat.Value, stat.LabelEn, stat.SortOrder },
            saveChanges: true,
            cancellationToken);

        return Result<AdminAboutStatDto>.Success(MapStat(stat));
    }

    /// <inheritdoc />
    public async Task<Result<AdminAboutStatDto>> UpdateStatAsync(
        int statId,
        SaveAboutStatApiRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.SortOrder is < 0 or > 100)
        {
            return Result<AdminAboutStatDto>.ValidationFailure(
                nameof(request.SortOrder),
                LocalizedText.Pick("SortOrder must be between 0 and 100.", "SortOrder 0 ilə 100 arasında olmalıdır.", language));
        }

        AboutStat? stat = await _db.AboutStats
            .FirstOrDefaultAsync(s => s.Id == statId, cancellationToken);

        if (stat is null)
        {
            return Result<AdminAboutStatDto>.NotFound(
                LocalizedText.Pick($"About statistic #{statId} was not found.", $"#{statId} nömrəli Haqqımızda statistikası tapılmadı.", language),
                "ABOUT_STAT_NOT_FOUND");
        }

        stat.Value = request.Value.Trim();
        stat.LabelEn = request.LabelEn.Trim();
        stat.LabelAz = request.LabelAz.Trim();
        stat.UnitEn = TrimOrNull(request.UnitEn);
        stat.UnitAz = TrimOrNull(request.UnitAz);
        stat.SortOrder = request.SortOrder;

        await _auditService.LogAsync(
            "AdminAboutStatUpdated",
            "AboutStat",
            stat.Id.ToString(),
            new { stat.Value, stat.LabelEn, stat.SortOrder },
            saveChanges: false,
            cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        return Result<AdminAboutStatDto>.Success(MapStat(stat));
    }

    /// <inheritdoc />
    public async Task<Result> DeleteStatAsync(int statId, CancellationToken cancellationToken = default)
    {
        AboutStat? stat = await _db.AboutStats.FirstOrDefaultAsync(s => s.Id == statId, cancellationToken);
        if (stat is null)
        {
            return Result.NotFound(
                LocalizedText.Pick($"About statistic #{statId} was not found.", $"#{statId} nömrəli Haqqımızda statistikası tapılmadı.", _localization.GetCurrentLanguage()),
                "ABOUT_STAT_NOT_FOUND");
        }

        string label = stat.LabelEn;
        _db.AboutStats.Remove(stat);

        await _auditService.LogAsync(
            "AdminAboutStatDeleted",
            "AboutStat",
            statId.ToString(),
            new { label },
            saveChanges: false,
            cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<AdminAboutStatDto>>> ReorderStatsAsync(
        ReorderIdsRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var sortMap = new Dictionary<int, int>();
        if (request.Items is not null && request.Items.Count > 0)
        {
            foreach (ReorderSortItem item in request.Items.Where(x => x.Id > 0))
            {
                sortMap[item.Id] = Math.Clamp(item.SortOrder, 0, 100);
            }
        }
        else if (request.Ids is not null && request.Ids.Count > 0)
        {
            int sort = 1;
            foreach (int id in request.Ids.Where(id => id > 0).Distinct())
            {
                sortMap[id] = sort++;
            }
        }

        if (sortMap.Count == 0)
        {
            return Result<IReadOnlyList<AdminAboutStatDto>>.ValidationFailure(
                nameof(request.Ids),
                LocalizedText.Pick(
                    "Provide statistic IDs or SortOrder pairs to reorder.",
                    "Sıralamanı dəyişmək üçün statistika ID-ləri və ya SortOrder cütləri daxil edin.",
                    _localization.GetCurrentLanguage()));
        }

        List<AboutStat> stats = await _db.AboutStats
            .Where(s => sortMap.Keys.Contains(s.Id))
            .ToListAsync(cancellationToken);

        foreach (AboutStat stat in stats)
        {
            stat.SortOrder = sortMap[stat.Id];
        }

        await _auditService.LogAsync(
            "AdminAboutStatsReordered",
            "AboutStat",
            null,
            new { sortMap },
            saveChanges: false,
            cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);

        List<AdminAboutStatDto> ordered = await _db.AboutStats
            .AsNoTracking()
            .OrderBy(s => s.SortOrder)
            .Select(s => MapStat(s))
            .ToListAsync(cancellationToken);

        return Result<IReadOnlyList<AdminAboutStatDto>>.Success(ordered);
    }

    /// <inheritdoc />
    public async Task<Result<RestaurantInfoApiModel>> GetRestaurantInfoAsync(CancellationToken cancellationToken = default)
    {
        RestaurantInfo? info = await _db.RestaurantInfos
            .AsNoTracking()
            .OrderBy(r => r.Id)
            .FirstOrDefaultAsync(cancellationToken);

        return info is null
            ? Result<RestaurantInfoApiModel>.NotFound(
                LocalizedText.Pick(
                    "Restaurant information record was not found.",
                    "Restoran məlumat qeydi tapılmadı.",
                    _localization.GetCurrentLanguage()),
                "RESTAURANT_INFO_NOT_FOUND")
            : Result<RestaurantInfoApiModel>.Success(MapRestaurantInfo(info));
    }

    /// <inheritdoc />
    public async Task<Result<RestaurantInfoApiModel>> UpdateRestaurantInfoAsync(
        RestaurantInfoApiModel request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        ValidationSummary validation = await _restaurantInfoValidator.ValidateAsync(request, language, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<RestaurantInfoApiModel>.ValidationFailure(validation.ToDictionary(), validation.GetSummaryMessage(language));
        }

        RestaurantInfo? info = await _db.RestaurantInfos
            .OrderBy(r => r.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (info is null)
        {
            return Result<RestaurantInfoApiModel>.NotFound(
                LocalizedText.Pick(
                    "Restaurant information record was not found.",
                    "Restoran məlumat qeydi tapılmadı.",
                    language),
                "RESTAURANT_INFO_NOT_FOUND");
        }

        info.BrandName = request.BrandName.Trim();
        info.AddressEn = request.AddressEn.Trim();
        info.AddressAz = request.AddressAz.Trim();
        info.Phone = request.Phone.Trim();
        info.Email = request.Email.Trim();
        info.WorkingHoursEn = request.WorkingHoursEn.Trim();
        info.WorkingHoursAz = request.WorkingHoursAz.Trim();
        info.OpeningTime = request.OpeningTime;
        info.KitchenClosingTime = request.KitchenClosingTime;
        info.ClosingTime = request.ClosingTime;
        info.Latitude = request.Latitude;
        info.Longitude = request.Longitude;
        info.MapZoom = request.MapZoom;
        info.InstagramUrl = TrimOrNull(request.InstagramUrl);
        info.TaglineEn = TrimOrNull(request.TaglineEn);
        info.TaglineAz = TrimOrNull(request.TaglineAz);

        await _auditService.LogAsync(
            "AdminRestaurantInfoUpdated",
            "RestaurantInfo",
            info.Id.ToString(),
            new { info.BrandName, info.Phone, info.OpeningTime, info.ClosingTime },
            saveChanges: false,
            cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        return Result<RestaurantInfoApiModel>.Success(MapRestaurantInfo(info));
    }

    /// <inheritdoc />
    public async Task<Result<PagedResult<AdminApiGiftCardDto>>> GetGiftCardsAsync(
        GiftCardStatus? status,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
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
                (g.SenderName != null && g.SenderName.Contains(term)));
        }

        query = query.OrderByDescending(g => g.CreatedAtUtc);

        PagedResult<AdminApiGiftCardDto> paged = await query.ToPagedResultAsync(
            page,
            pageSize,
            MapGiftCard,
            maxPageSize: 100,
            cancellationToken: cancellationToken);

        return Result<PagedResult<AdminApiGiftCardDto>>.Success(paged);
    }

    /// <inheritdoc />
    public async Task<Result<AdminApiGiftCardDto>> UpdateGiftCardStatusAsync(
        int id,
        UpdateGiftCardStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        Language language = _localization.GetCurrentLanguage();
        if (!Enum.IsDefined(request.Status))
        {
            return Result<AdminApiGiftCardDto>.ValidationFailure(
                nameof(request.Status),
                LocalizedText.Pick("Invalid gift card status.", "Yanlış hədiyyə kartı statusu.", language));
        }

        GiftCard? card = await _db.GiftCards
            .Include(g => g.Order)
            .FirstOrDefaultAsync(g => g.Id == id, cancellationToken);

        if (card is null)
        {
            return Result<AdminApiGiftCardDto>.NotFound(
                LocalizedText.Pick($"Gift card #{id} was not found.", $"#{id} nömrəli hədiyyə kartı tapılmadı.", language),
                "GIFTCARD_NOT_FOUND");
        }

        GiftCardStatus previousStatus = card.Status;
        card.Status = request.Status;

        if (request.Status == GiftCardStatus.Redeemed)
        {
            card.RemainingBalanceUsd = 0m;
            card.RemainingBalanceAzn = 0m;
            card.RedeemedAtUtc ??= _timeProvider.GetUtcNow().UtcDateTime;
        }
        else if (request.Status == GiftCardStatus.Active)
        {
            if (card.RemainingBalanceUsd == 0m && card.RemainingBalanceAzn == 0m)
            {
                card.RemainingBalanceUsd = card.InitialAmountUsd;
                card.RemainingBalanceAzn = card.InitialAmountAzn;
            }
            card.RedeemedAtUtc = null;
        }

        await _auditService.LogAsync(
            "AdminGiftCardStatusUpdated",
            "GiftCard",
            card.Id.ToString(),
            new { card.Code, previousStatus, newStatus = card.Status },
            saveChanges: false,
            cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        return Result<AdminApiGiftCardDto>.Success(MapGiftCard(card));
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<AdminAppSettingDto>>> GetNonCriticalSettingsAsync(
        CancellationToken cancellationToken = default)
    {
        List<AppSetting> all = await _db.AppSettings
            .AsNoTracking()
            .OrderBy(s => s.Key)
            .ToListAsync(cancellationToken);

        List<AdminAppSettingDto> nonCritical = all
            .Where(s => !AdminAppSettingValidationRules.CriticalSystemKeys.Contains(s.Key))
            .Select(MapSetting)
            .ToList();

        return Result<IReadOnlyList<AdminAppSettingDto>>.Success(nonCritical);
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<AdminAppSettingDto>>> UpdateNonCriticalSettingsAsync(
        UpdateAdminSettingsRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.Settings is null || request.Settings.Count == 0)
        {
            return Result<IReadOnlyList<AdminAppSettingDto>>.ValidationFailure(
                nameof(request.Settings),
                LocalizedText.Pick("Provide at least one setting entry to update.", "Yeniləmək üçün ən azı bir parametr daxil edin.", language));
        }

        string? blockedKey = request.Settings
            .Select(s => s.Key?.Trim())
            .FirstOrDefault(k => !string.IsNullOrWhiteSpace(k) &&
                                 AdminAppSettingValidationRules.CriticalSystemKeys.Contains(k));

        if (blockedKey is not null)
        {
            return Result<IReadOnlyList<AdminAppSettingDto>>.Failure(
                LocalizedText.Pick(
                    $"Critical system setting '{blockedKey}' can only be modified by SuperAdmin.",
                    $"'{blockedKey}' kritik sistem parametri yalnız SuperAdmin tərəfindən dəyişdirilə bilər.",
                    language),
                ErrorKind.Forbidden,
                "CRITICAL_SETTING_SUPERADMIN_ONLY");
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
            return Result<IReadOnlyList<AdminAppSettingDto>>.ValidationFailure(
                errors,
                LocalizedText.Pick("One or more settings failed validation.", "Bir və ya bir neçə parametr yoxlamadan keçmədi.", language));
        }

        await _auditService.LogAsync(
            "AdminSettingsUpdated",
            "AppSetting",
            null,
            new { updatedKeys },
            saveChanges: false,
            cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        return await GetNonCriticalSettingsAsync(cancellationToken);
    }

    private static AdminAboutApiDto MapAbout(AboutSection a) =>
        new(
            a.Id,
            a.TitleEn,
            a.TitleAz,
            a.SubtitleEn,
            a.SubtitleAz,
            a.StoryParagraph1En,
            a.StoryParagraph1Az,
            a.StoryParagraph2En,
            a.StoryParagraph2Az,
            a.StoryParagraph3En,
            a.StoryParagraph3Az,
            a.PhilosophyEn,
            a.PhilosophyAz,
            a.ChefName,
            a.ChefRoleEn,
            a.ChefRoleAz,
            a.ChefQuoteEn,
            a.ChefQuoteAz,
            a.PrimaryImageUrl,
            a.SecondaryImageUrl,
            a.ChefImageUrl,
            a.Stats.OrderBy(s => s.SortOrder).Select(MapStat).ToList());

    private static AdminAboutStatDto MapStat(AboutStat s) =>
        new(s.Id, s.Value, s.LabelEn, s.LabelAz, s.UnitEn, s.UnitAz, s.SortOrder);

    private static RestaurantInfoApiModel MapRestaurantInfo(RestaurantInfo info) =>
        new()
        {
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

    private static AdminApiGiftCardDto MapGiftCard(GiftCard g) =>
        new(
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
            g.CreatedAtUtc);

    private static AdminAppSettingDto MapSetting(AppSetting s) =>
        new(s.Id, s.Key, s.Value, s.ValueType, s.DescriptionEn ?? string.Empty, s.DescriptionAz ?? string.Empty);

    private static string? TrimOrNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
