// File: Services/Implementations/AdminMenuApiService.cs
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
using Brasa.Services.Search;
using Microsoft.EntityFrameworkCore;

namespace Brasa.Services.Implementations;

/// <summary>
/// Admin catalog CRUD service covering categories, dishes, option links, availability toggles,
/// soft delete/restore, and explicit drag-and-drop sort ordering.
/// </summary>
public sealed class AdminMenuApiService : IAdminMenuApiService
{
    private readonly BrasaDbContext _db;
    private readonly IRequestValidator<SaveMenuCategoryApiRequest> _categoryValidator;
    private readonly IRequestValidator<SaveMenuItemApiRequest> _itemValidator;
    private readonly IAuditService _auditService;
    private readonly ILocalizationService _localization;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new <see cref="AdminMenuApiService"/>.
    /// </summary>
    public AdminMenuApiService(
        BrasaDbContext db,
        IRequestValidator<SaveMenuCategoryApiRequest> categoryValidator,
        IRequestValidator<SaveMenuItemApiRequest> itemValidator,
        IAuditService auditService,
        ILocalizationService localization,
        TimeProvider timeProvider)
    {
        _db = db;
        _categoryValidator = categoryValidator;
        _itemValidator = itemValidator;
        _auditService = auditService;
        _localization = localization;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<AdminApiMenuCategoryDto>>> GetCategoriesAsync(
        CancellationToken cancellationToken = default)
    {
        List<AdminApiMenuCategoryDto> rows = await _db.MenuCategories
            .AsNoTracking()
            .OrderBy(c => c.SortOrder)
            .ThenBy(c => c.NameEn)
            .Select(c => new AdminApiMenuCategoryDto(
                c.Id,
                c.Slug,
                c.NameEn,
                c.NameAz,
                c.DescriptionEn,
                c.DescriptionAz,
                c.IconKey,
                c.SortOrder,
                c.IsActive,
                c.Items.Count))
            .ToListAsync(cancellationToken);

        return Result<IReadOnlyList<AdminApiMenuCategoryDto>>.Success(rows);
    }

    /// <inheritdoc />
    public async Task<Result<AdminApiMenuCategoryDto>> CreateCategoryAsync(
        SaveMenuCategoryApiRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        ValidationSummary validation = await _categoryValidator.ValidateAsync(request, language, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<AdminApiMenuCategoryDto>.ValidationFailure(validation.ToDictionary(), validation.GetSummaryMessage(language));
        }

        string slug = request.Slug.Trim().ToLowerInvariant();
        bool slugTaken = await _db.MenuCategories
            .AnyAsync(c => c.Slug == slug, cancellationToken);

        if (slugTaken)
        {
            return Result<AdminApiMenuCategoryDto>.Conflict(
                LocalizedText.Pick(
                    $"Category slug '{slug}' already exists.",
                    $"'{slug}' kateqoriya slug-ı artıq mövcuddur.",
                    language),
                "CATEGORY_SLUG_EXISTS");
        }

        var category = new MenuCategory
        {
            Slug = slug,
            NameEn = request.NameEn.Trim(),
            NameAz = request.NameAz.Trim(),
            DescriptionEn = TrimOrNull(request.DescriptionEn),
            DescriptionAz = TrimOrNull(request.DescriptionAz),
            IconKey = string.IsNullOrWhiteSpace(request.IconKey) ? "flame" : request.IconKey.Trim(),
            SortOrder = request.SortOrder,
            IsActive = request.IsActive
        };

        _db.MenuCategories.Add(category);
        await _db.SaveChangesAsync(cancellationToken);

        await _auditService.LogAsync(
            "AdminMenuCategoryCreated",
            "MenuCategory",
            category.Id.ToString(),
            new { category.Slug, category.NameEn, category.IsActive },
            saveChanges: true,
            cancellationToken);

        return Result<AdminApiMenuCategoryDto>.Success(MapCategory(category, itemCount: 0));
    }

    /// <inheritdoc />
    public async Task<Result<AdminApiMenuCategoryDto>> UpdateCategoryAsync(
        int id,
        SaveMenuCategoryApiRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        ValidationSummary validation = await _categoryValidator.ValidateAsync(request, language, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<AdminApiMenuCategoryDto>.ValidationFailure(validation.ToDictionary(), validation.GetSummaryMessage(language));
        }

        MenuCategory? category = await _db.MenuCategories
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

        if (category is null)
        {
            return Result<AdminApiMenuCategoryDto>.NotFound(
                LocalizedText.Pick($"Menu category #{id} was not found.", $"#{id} menyu kateqoriyası tapılmadı.", language),
                "CATEGORY_NOT_FOUND");
        }

        string slug = request.Slug.Trim().ToLowerInvariant();
        bool slugTaken = await _db.MenuCategories
            .AnyAsync(c => c.Slug == slug && c.Id != id, cancellationToken);

        if (slugTaken)
        {
            return Result<AdminApiMenuCategoryDto>.Conflict(
                LocalizedText.Pick(
                    $"Category slug '{slug}' is already used by another category.",
                    $"'{slug}' slug-ı başqa kateqoriyada istifadə olunur.",
                    language),
                "CATEGORY_SLUG_EXISTS");
        }

        category.Slug = slug;
        category.NameEn = request.NameEn.Trim();
        category.NameAz = request.NameAz.Trim();
        category.DescriptionEn = TrimOrNull(request.DescriptionEn);
        category.DescriptionAz = TrimOrNull(request.DescriptionAz);
        category.IconKey = string.IsNullOrWhiteSpace(request.IconKey) ? "flame" : request.IconKey.Trim();
        category.SortOrder = request.SortOrder;
        category.IsActive = request.IsActive;

        List<MenuItem> categoryItems = await _db.MenuItems
            .IgnoreQueryFilters()
            .Where(i => i.CategoryId == category.Id)
            .ToListAsync(cancellationToken);
        foreach (MenuItem mi in categoryItems)
        {
            mi.NormalizedSearchText = SearchTextBuilder.Build(mi, category);
        }

        await _auditService.LogAsync(
            "AdminMenuCategoryUpdated",
            "MenuCategory",
            category.Id.ToString(),
            new { category.Slug, category.NameEn, category.SortOrder, category.IsActive },
            saveChanges: false,
            cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);

        int itemCount = await _db.MenuItems.CountAsync(i => i.CategoryId == category.Id, cancellationToken);
        return Result<AdminApiMenuCategoryDto>.Success(MapCategory(category, itemCount));
    }

    /// <inheritdoc />
    public async Task<Result<AdminApiMenuCategoryDto>> ToggleCategoryActiveAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        MenuCategory? category = await _db.MenuCategories
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

        if (category is null)
        {
            return Result<AdminApiMenuCategoryDto>.NotFound(
                LocalizedText.Pick($"Menu category #{id} was not found.", $"#{id} menyu kateqoriyası tapılmadı.", _localization.GetCurrentLanguage()),
                "CATEGORY_NOT_FOUND");
        }

        category.IsActive = !category.IsActive;

        await _auditService.LogAsync(
            "AdminMenuCategoryToggled",
            "MenuCategory",
            category.Id.ToString(),
            new { category.Slug, category.IsActive },
            saveChanges: false,
            cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);

        int itemCount = await _db.MenuItems.CountAsync(i => i.CategoryId == category.Id, cancellationToken);
        return Result<AdminApiMenuCategoryDto>.Success(MapCategory(category, itemCount));
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<AdminApiMenuCategoryDto>>> ReorderCategoriesAsync(
        ReorderIdsRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        Dictionary<int, int> sortMap = BuildSortMap(request);
        if (sortMap.Count == 0)
        {
            return Result<IReadOnlyList<AdminApiMenuCategoryDto>>.ValidationFailure(
                nameof(request.Ids),
                LocalizedText.Pick(
                    "Provide category IDs or SortOrder pairs to reorder.",
                    "Sıralamanı dəyişmək üçün kateqoriya ID-ləri və ya SortOrder cütləri daxil edin.",
                    _localization.GetCurrentLanguage()));
        }

        List<MenuCategory> categories = await _db.MenuCategories
            .Where(c => sortMap.Keys.Contains(c.Id))
            .ToListAsync(cancellationToken);

        foreach (MenuCategory category in categories)
        {
            category.SortOrder = sortMap[category.Id];
        }

        await _auditService.LogAsync(
            "AdminMenuCategoriesReordered",
            "MenuCategory",
            null,
            new { sortMap },
            saveChanges: false,
            cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        return await GetCategoriesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<AdminMenuOptionDto>>> GetOptionsAsync(
        CancellationToken cancellationToken = default)
    {
        List<AdminMenuOptionDto> options = await _db.MenuItemOptions
            .AsNoTracking()
            .OrderBy(o => o.OptionType)
            .ThenBy(o => o.SortOrder)
            .ThenBy(o => o.NameEn)
            .Select(o => new AdminMenuOptionDto(
                o.Id,
                o.Code,
                o.NameEn,
                o.NameAz,
                o.OptionType,
                o.Applicability,
                o.ExtraPriceUsd,
                o.ExtraPriceAzn,
                o.IsRequired,
                o.IsAvailable,
                o.SortOrder))
            .ToListAsync(cancellationToken);

        return Result<IReadOnlyList<AdminMenuOptionDto>>.Success(options);
    }

    /// <inheritdoc />
    public async Task<Result<PagedResult<AdminApiMenuItemDto>>> GetItemsAsync(
        int? categoryId,
        string? search,
        bool includeDeleted,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        IQueryable<MenuItem> query = includeDeleted
            ? _db.MenuItems.IgnoreQueryFilters().AsNoTracking()
            : _db.MenuItems.AsNoTracking();

        query = query
            .Include(i => i.Category)
            .Include(i => i.OptionLinks);

        if (categoryId.HasValue)
        {
            query = query.Where(i => i.CategoryId == categoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim();
            query = query.Where(i =>
                i.NameEn.Contains(term) ||
                i.NameAz.Contains(term) ||
                i.Slug.Contains(term));
        }

        query = query
            .OrderBy(i => i.IsDeleted)
            .ThenBy(i => i.Category != null ? i.Category.SortOrder : int.MaxValue)
            .ThenBy(i => i.SortOrder)
            .ThenBy(i => i.NameEn);

        PagedResult<AdminApiMenuItemDto> paged = await query.ToPagedResultAsync(
            page,
            pageSize,
            MapItem,
            maxPageSize: 100,
            cancellationToken: cancellationToken);

        return Result<PagedResult<AdminApiMenuItemDto>>.Success(paged);
    }

    /// <inheritdoc />
    public async Task<Result<AdminApiMenuItemDto>> CreateItemAsync(
        SaveMenuItemApiRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        ValidationSummary validation = await _itemValidator.ValidateAsync(request, language, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<AdminApiMenuItemDto>.ValidationFailure(validation.ToDictionary(), validation.GetSummaryMessage(language));
        }

        MenuCategory? category = await _db.MenuCategories
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == request.CategoryId, cancellationToken);

        if (category is null)
        {
            return Result<AdminApiMenuItemDto>.NotFound(
                LocalizedText.Pick($"Menu category #{request.CategoryId} was not found.", $"#{request.CategoryId} menyu kateqoriyası tapılmadı.", language),
                "CATEGORY_NOT_FOUND");
        }

        string slug = request.Slug.Trim().ToLowerInvariant();
        bool slugTaken = await _db.MenuItems
            .IgnoreQueryFilters()
            .AnyAsync(i => i.Slug == slug, cancellationToken);

        if (slugTaken)
        {
            return Result<AdminApiMenuItemDto>.Conflict(
                LocalizedText.Pick($"Dish slug '{slug}' already exists.", $"'{slug}' yemək slug-ı artıq mövcuddur.", language),
                "MENU_ITEM_SLUG_EXISTS");
        }

        List<MenuItemOptionLinkInput> normalizedLinks = DeduplicateOptionLinks(request.OptionLinks);
        if (normalizedLinks.Count > 0)
        {
            List<int> optionIds = normalizedLinks.Select(l => l.MenuItemOptionId).ToList();
            int existingCount = await _db.MenuItemOptions
                .CountAsync(o => optionIds.Contains(o.Id), cancellationToken);

            if (existingCount != optionIds.Count)
            {
                return Result<AdminApiMenuItemDto>.ValidationFailure(
                    nameof(request.OptionLinks),
                    LocalizedText.Pick(
                        "One or more referenced MenuItemOptionId values do not exist.",
                        "Qeyd edilən seçim ID-lərindən biri və ya bir neçəsi mövcud deyil.",
                        language));
            }
        }

        var item = new MenuItem
        {
            CategoryId = category.Id,
            Slug = slug,
            NameEn = request.NameEn.Trim(),
            NameAz = request.NameAz.Trim(),
            DescriptionEn = request.DescriptionEn.Trim(),
            DescriptionAz = request.DescriptionAz.Trim(),
            ImageUnsplashId = (request.ImageUnsplashId ?? string.Empty).Trim(),
            PrepMinutes = request.PrepMinutes,
            PriceUsd = decimal.Round(request.PriceUsd, 2, MidpointRounding.AwayFromZero),
            PriceAzn = decimal.Round(request.PriceAzn, 2, MidpointRounding.AwayFromZero),
            DietTags = request.DietTags,
            ApplicableOptionKind = request.ApplicableOptionKind,
            IsAvailable = request.IsAvailable,
            IsFeatured = request.IsFeatured,
            SortOrder = request.SortOrder
        };
        item.NormalizedSearchText = SearchTextBuilder.Build(item, category);

        foreach (MenuItemOptionLinkInput link in normalizedLinks)
        {
            item.OptionLinks.Add(new MenuItemOptionLink
            {
                MenuItemOptionId = link.MenuItemOptionId,
                IsDefault = link.IsDefault,
                SortOrder = link.SortOrder
            });
        }

        _db.MenuItems.Add(item);
        await _db.SaveChangesAsync(cancellationToken);

        await _auditService.LogAsync(
            "AdminMenuItemCreated",
            "MenuItem",
            item.Id.ToString(),
            new { item.Slug, item.NameEn, item.PriceUsd, item.PriceAzn, optionCount = item.OptionLinks.Count },
            saveChanges: true,
            cancellationToken);

        item.Category = category;
        return Result<AdminApiMenuItemDto>.Success(MapItem(item));
    }

    /// <inheritdoc />
    public async Task<Result<AdminApiMenuItemDto>> UpdateItemAsync(
        int id,
        SaveMenuItemApiRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        ValidationSummary validation = await _itemValidator.ValidateAsync(request, language, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<AdminApiMenuItemDto>.ValidationFailure(validation.ToDictionary(), validation.GetSummaryMessage(language));
        }

        MenuItem? item = await _db.MenuItems
            .IgnoreQueryFilters()
            .Include(i => i.Category)
            .Include(i => i.OptionLinks)
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken);

        if (item is null)
        {
            return Result<AdminApiMenuItemDto>.NotFound(
                LocalizedText.Pick($"Menu item #{id} was not found.", $"#{id} yemək tapılmadı.", language),
                "MENU_ITEM_NOT_FOUND");
        }

        MenuCategory? category = await _db.MenuCategories
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == request.CategoryId, cancellationToken);

        if (category is null)
        {
            return Result<AdminApiMenuItemDto>.NotFound(
                LocalizedText.Pick($"Menu category #{request.CategoryId} was not found.", $"#{request.CategoryId} kateqoriya tapılmadı.", language),
                "CATEGORY_NOT_FOUND");
        }

        string slug = request.Slug.Trim().ToLowerInvariant();
        bool slugTaken = await _db.MenuItems
            .IgnoreQueryFilters()
            .AnyAsync(i => i.Slug == slug && i.Id != id, cancellationToken);

        if (slugTaken)
        {
            return Result<AdminApiMenuItemDto>.Conflict(
                LocalizedText.Pick($"Dish slug '{slug}' already exists.", $"'{slug}' yemək slug-ı artıq mövcuddur.", language),
                "MENU_ITEM_SLUG_EXISTS");
        }

        List<MenuItemOptionLinkInput> normalizedLinks = DeduplicateOptionLinks(request.OptionLinks);
        if (normalizedLinks.Count > 0)
        {
            List<int> optionIds = normalizedLinks.Select(l => l.MenuItemOptionId).ToList();
            int existingCount = await _db.MenuItemOptions
                .CountAsync(o => optionIds.Contains(o.Id), cancellationToken);

            if (existingCount != optionIds.Count)
            {
                return Result<AdminApiMenuItemDto>.ValidationFailure(
                    nameof(request.OptionLinks),
                    LocalizedText.Pick(
                        "One or more referenced MenuItemOptionId values do not exist.",
                        "Qeyd edilən seçim ID-lərindən biri və ya bir neçəsi mövcud deyil.",
                        language));
            }
        }

        item.CategoryId = category.Id;
        item.Category = category;
        item.Slug = slug;
        item.NameEn = request.NameEn.Trim();
        item.NameAz = request.NameAz.Trim();
        item.DescriptionEn = request.DescriptionEn.Trim();
        item.DescriptionAz = request.DescriptionAz.Trim();
        item.ImageUnsplashId = (request.ImageUnsplashId ?? string.Empty).Trim();
        item.PrepMinutes = request.PrepMinutes;
        item.PriceUsd = decimal.Round(request.PriceUsd, 2, MidpointRounding.AwayFromZero);
        item.PriceAzn = decimal.Round(request.PriceAzn, 2, MidpointRounding.AwayFromZero);
        item.DietTags = request.DietTags;
        item.ApplicableOptionKind = request.ApplicableOptionKind;
        item.IsAvailable = request.IsAvailable;
        item.IsFeatured = request.IsFeatured;
        item.SortOrder = request.SortOrder;
        item.NormalizedSearchText = SearchTextBuilder.Build(item, category);

        SyncOptionLinks(item, normalizedLinks);

        await _auditService.LogAsync(
            "AdminMenuItemUpdated",
            "MenuItem",
            item.Id.ToString(),
            new { item.Slug, item.NameEn, item.PriceUsd, item.PriceAzn, optionCount = item.OptionLinks.Count },
            saveChanges: false,
            cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        return Result<AdminApiMenuItemDto>.Success(MapItem(item));
    }

    /// <inheritdoc />
    public async Task<Result<AdminApiMenuItemDto>> ToggleItemAvailabilityAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        MenuItem? item = await _db.MenuItems
            .Include(i => i.Category)
            .Include(i => i.OptionLinks)
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken);

        if (item is null)
        {
            return Result<AdminApiMenuItemDto>.NotFound(
                LocalizedText.Pick($"Menu item #{id} was not found.", $"#{id} menyu məhsulu tapılmadı.", _localization.GetCurrentLanguage()),
                "MENU_ITEM_NOT_FOUND");
        }

        item.IsAvailable = !item.IsAvailable;

        await _auditService.LogAsync(
            "AdminMenuItemAvailabilityToggled",
            "MenuItem",
            item.Id.ToString(),
            new { item.Slug, item.IsAvailable },
            saveChanges: false,
            cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        return Result<AdminApiMenuItemDto>.Success(MapItem(item));
    }

    /// <inheritdoc />
    public async Task<Result> SoftDeleteItemAsync(int id, CancellationToken cancellationToken = default)
    {
        MenuItem? item = await _db.MenuItems.FirstOrDefaultAsync(i => i.Id == id, cancellationToken);
        if (item is null)
        {
            return Result.NotFound(
                LocalizedText.Pick($"Menu item #{id} was not found.", $"#{id} menyu məhsulu tapılmadı.", _localization.GetCurrentLanguage()),
                "MENU_ITEM_NOT_FOUND");
        }

        item.IsDeleted = true;
        item.DeletedAtUtc = _timeProvider.GetUtcNow().UtcDateTime;

        await _auditService.LogAsync(
            "AdminMenuItemDeleted",
            "MenuItem",
            item.Id.ToString(),
            new { item.Slug, item.NameEn },
            saveChanges: false,
            cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result<AdminApiMenuItemDto>> RestoreItemAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        MenuItem? item = await _db.MenuItems
            .IgnoreQueryFilters()
            .Include(i => i.Category)
            .Include(i => i.OptionLinks)
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken);

        if (item is null)
        {
            return Result<AdminApiMenuItemDto>.NotFound(
                LocalizedText.Pick($"Menu item #{id} was not found.", $"#{id} menyu məhsulu tapılmadı.", _localization.GetCurrentLanguage()),
                "MENU_ITEM_NOT_FOUND");
        }

        item.IsDeleted = false;
        item.DeletedAtUtc = null;

        await _auditService.LogAsync(
            "AdminMenuItemRestored",
            "MenuItem",
            item.Id.ToString(),
            new { item.Slug, item.NameEn },
            saveChanges: false,
            cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        return Result<AdminApiMenuItemDto>.Success(MapItem(item));
    }

    /// <inheritdoc />
    public async Task<Result> ReorderItemsAsync(
        ReorderIdsRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        Dictionary<int, int> sortMap = BuildSortMap(request);
        if (sortMap.Count == 0)
        {
            string message = LocalizedText.Pick(
                "Provide menu item IDs or SortOrder pairs to reorder.",
                "Sıralamanı dəyişmək üçün menyu məhsul ID-ləri və ya SortOrder cütləri daxil edin.",
                _localization.GetCurrentLanguage());

            var errors = new Dictionary<string, string[]>
            {
                [nameof(request.Ids)] = new[] { message }
            };
            return Result.ValidationFailure(errors, message);
        }

        List<MenuItem> items = await _db.MenuItems
            .Where(i => sortMap.Keys.Contains(i.Id))
            .ToListAsync(cancellationToken);

        foreach (MenuItem item in items)
        {
            item.SortOrder = sortMap[item.Id];
        }

        await _auditService.LogAsync(
            "AdminMenuItemsReordered",
            "MenuItem",
            null,
            new { sortMap },
            saveChanges: false,
            cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    private void SyncOptionLinks(MenuItem item, IReadOnlyList<MenuItemOptionLinkInput> links)
    {
        HashSet<int> targetOptionIds = links.Select(l => l.MenuItemOptionId).ToHashSet();
        List<MenuItemOptionLink> toRemove = item.OptionLinks
            .Where(l => !targetOptionIds.Contains(l.MenuItemOptionId))
            .ToList();

        foreach (MenuItemOptionLink link in toRemove)
        {
            item.OptionLinks.Remove(link);
            _db.MenuItemOptionLinks.Remove(link);
        }

        foreach (MenuItemOptionLinkInput input in links)
        {
            MenuItemOptionLink? existing = item.OptionLinks
                .FirstOrDefault(l => l.MenuItemOptionId == input.MenuItemOptionId);

            if (existing is null)
            {
                item.OptionLinks.Add(new MenuItemOptionLink
                {
                    MenuItemId = item.Id,
                    MenuItemOptionId = input.MenuItemOptionId,
                    IsDefault = input.IsDefault,
                    SortOrder = input.SortOrder
                });
            }
            else
            {
                existing.IsDefault = input.IsDefault;
                existing.SortOrder = input.SortOrder;
            }
        }
    }

    private static List<MenuItemOptionLinkInput> DeduplicateOptionLinks(
        IReadOnlyList<MenuItemOptionLinkInput>? inputs)
    {
        if (inputs is null || inputs.Count == 0)
        {
            return new List<MenuItemOptionLinkInput>();
        }

        return inputs
            .Where(l => l.MenuItemOptionId > 0)
            .GroupBy(l => l.MenuItemOptionId)
            .Select((g, index) =>
            {
                MenuItemOptionLinkInput first = g.First();
                return new MenuItemOptionLinkInput
                {
                    MenuItemOptionId = first.MenuItemOptionId,
                    IsDefault = first.IsDefault,
                    SortOrder = first.SortOrder > 0 ? first.SortOrder : index + 1
                };
            })
            .ToList();
    }

    private static Dictionary<int, int> BuildSortMap(ReorderIdsRequest request)
    {
        var map = new Dictionary<int, int>();

        if (request.Items is not null && request.Items.Count > 0)
        {
            foreach (ReorderSortItem item in request.Items.Where(x => x.Id > 0))
            {
                map[item.Id] = Math.Clamp(item.SortOrder, 0, 1000);
            }

            return map;
        }

        if (request.Ids is not null && request.Ids.Count > 0)
        {
            int sort = 1;
            foreach (int id in request.Ids.Where(id => id > 0).Distinct())
            {
                map[id] = sort++;
            }
        }

        return map;
    }

    private static AdminApiMenuCategoryDto MapCategory(MenuCategory c, int itemCount) =>
        new(
            c.Id,
            c.Slug,
            c.NameEn,
            c.NameAz,
            c.DescriptionEn,
            c.DescriptionAz,
            c.IconKey,
            c.SortOrder,
            c.IsActive,
            itemCount);

    private static AdminApiMenuItemDto MapItem(MenuItem i) =>
        new(
            i.Id,
            i.CategoryId,
            i.Category?.NameEn ?? string.Empty,
            i.Slug,
            i.NameEn,
            i.NameAz,
            i.DescriptionEn,
            i.DescriptionAz,
            i.ImageUnsplashId,
            i.ImageUrl,
            i.PrepMinutes,
            i.PriceUsd,
            i.PriceAzn,
            i.DietTags,
            i.ApplicableOptionKind,
            i.IsAvailable,
            i.IsFeatured,
            i.IsDeleted,
            i.SortOrder,
            i.OptionLinks
                .OrderBy(l => l.SortOrder)
                .Select(l => new MenuItemOptionLinkInput
                {
                    MenuItemOptionId = l.MenuItemOptionId,
                    IsDefault = l.IsDefault,
                    SortOrder = l.SortOrder
                })
                .ToList());

    private static string? TrimOrNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
