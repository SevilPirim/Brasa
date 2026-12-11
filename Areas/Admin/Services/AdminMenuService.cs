// File: Areas/Admin/Services/AdminMenuService.cs
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Areas.Admin.Models;
using Brasa.Data;
using Brasa.Domain.Entities;
using Brasa.Domain.Enums;
using Brasa.Services.Common;
using Brasa.Services.Search;
using Microsoft.EntityFrameworkCore;

namespace Brasa.Areas.Admin.Services;

/// <summary>
/// Implements Admin CRUD workflows for menu categories, dishes, option links, availability, and soft deletion.
/// </summary>
public sealed class AdminMenuService : IAdminMenuService
{
    private readonly BrasaDbContext _db;

    /// <summary>
    /// Initializes a new <see cref="AdminMenuService"/>.
    /// </summary>
    public AdminMenuService(BrasaDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AdminMenuCategoryRow>> GetCategoriesAsync(CancellationToken cancellationToken = default)
    {
        Dictionary<int, int> counts = await _db.MenuItems
            .AsNoTracking()
            .GroupBy(m => m.CategoryId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count, cancellationToken);

        List<MenuCategory> categories = await _db.MenuCategories
            .AsNoTracking()
            .OrderBy(c => c.SortOrder)
            .ThenBy(c => c.Id)
            .ToListAsync(cancellationToken);

        return categories
            .Select(c => new AdminMenuCategoryRow(
                c.Id,
                c.Slug,
                c.NameEn,
                c.NameAz,
                c.IconKey,
                c.SortOrder,
                c.IsActive,
                counts.GetValueOrDefault(c.Id, 0)))
            .ToList();
    }

    /// <inheritdoc />
    public async Task<Result<MenuCategoryEditViewModel>> GetCategoryForEditAsync(
        int? id,
        CancellationToken cancellationToken = default)
    {
        if (id is null or <= 0)
        {
            int nextOrder = (await _db.MenuCategories.MaxAsync(c => (int?)c.SortOrder, cancellationToken) ?? 0) + 1;
            return Result<MenuCategoryEditViewModel>.Success(new MenuCategoryEditViewModel
            {
                SortOrder = nextOrder,
                IsActive = true
            });
        }

        MenuCategory? category = await _db.MenuCategories
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id.Value, cancellationToken);

        if (category is null)
        {
            return Result<MenuCategoryEditViewModel>.NotFound("Menu category not found.");
        }

        return Result<MenuCategoryEditViewModel>.Success(new MenuCategoryEditViewModel
        {
            Id = category.Id,
            Slug = category.Slug,
            NameEn = category.NameEn,
            NameAz = category.NameAz,
            DescriptionEn = category.DescriptionEn,
            DescriptionAz = category.DescriptionAz,
            IconKey = category.IconKey,
            SortOrder = category.SortOrder,
            IsActive = category.IsActive
        });
    }

    /// <inheritdoc />
    public async Task<Result<int>> SaveCategoryAsync(
        MenuCategoryEditViewModel model,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(model);

        string normalizedSlug = model.Slug.Trim().ToLowerInvariant();
        bool duplicateSlug = await _db.MenuCategories
            .AnyAsync(c => c.Slug.ToLower() == normalizedSlug && c.Id != model.Id, cancellationToken);

        if (duplicateSlug)
        {
            return Result<int>.ValidationFailure(nameof(model.Slug), $"Category slug '{normalizedSlug}' is already in use.");
        }

        MenuCategory entity;
        if (model.Id > 0)
        {
            entity = await _db.MenuCategories.FirstOrDefaultAsync(c => c.Id == model.Id, cancellationToken)
                ?? throw new InvalidOperationException($"Category #{model.Id} was not found.");
        }
        else
        {
            entity = new MenuCategory();
            _db.MenuCategories.Add(entity);
        }

        entity.Slug = normalizedSlug;
        entity.NameEn = model.NameEn.Trim();
        entity.NameAz = model.NameAz.Trim();
        entity.DescriptionEn = string.IsNullOrWhiteSpace(model.DescriptionEn) ? null : model.DescriptionEn.Trim();
        entity.DescriptionAz = string.IsNullOrWhiteSpace(model.DescriptionAz) ? null : model.DescriptionAz.Trim();
        entity.IconKey = model.IconKey.Trim();
        entity.SortOrder = model.SortOrder;
        entity.IsActive = model.IsActive;

        if (entity.Id > 0)
        {
            List<MenuItem> categoryItems = await _db.MenuItems
                .IgnoreQueryFilters()
                .Where(m => m.CategoryId == entity.Id)
                .ToListAsync(cancellationToken);
            foreach (MenuItem item in categoryItems)
            {
                item.NormalizedSearchText = SearchTextBuilder.Build(item, entity);
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
        return Result<int>.Success(entity.Id);
    }

    /// <inheritdoc />
    public async Task<Result<bool>> ToggleCategoryActiveAsync(int id, CancellationToken cancellationToken = default)
    {
        MenuCategory? category = await _db.MenuCategories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (category is null)
        {
            return Result<bool>.NotFound("Menu category not found.");
        }

        category.IsActive = !category.IsActive;
        await _db.SaveChangesAsync(cancellationToken);
        return Result<bool>.Success(category.IsActive);
    }

    /// <inheritdoc />
    public async Task<MenuItemListViewModel> GetItemsAsync(
        int? categoryId,
        string? search,
        bool showDeleted,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<AdminMenuCategoryRow> categories = await GetCategoriesAsync(cancellationToken);

        IQueryable<MenuItem> query = showDeleted
            ? _db.MenuItems.IgnoreQueryFilters().AsNoTracking()
            : _db.MenuItems.AsNoTracking();

        query = query
            .Include(m => m.Category)
            .Include(m => m.OptionLinks);

        if (categoryId is > 0)
        {
            query = query.Where(m => m.CategoryId == categoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim();
            query = query.Where(m =>
                m.NameEn.Contains(term) ||
                m.NameAz.Contains(term) ||
                m.Slug.Contains(term));
        }

        List<MenuItem> items = await query
            .OrderBy(m => m.IsDeleted)
            .ThenBy(m => m.Category!.SortOrder)
            .ThenBy(m => m.SortOrder)
            .ToListAsync(cancellationToken);

        return new MenuItemListViewModel
        {
            CategoryId = categoryId,
            Search = search,
            ShowDeleted = showDeleted,
            Categories = categories,
            Items = items.Select(m => new AdminMenuItemRow(
                m.Id,
                m.Slug,
                m.Category?.NameEn ?? "-",
                m.NameEn,
                m.NameAz,
                m.ImageUrl,
                m.PriceUsd,
                m.PriceAzn,
                m.PrepMinutes,
                m.DietTags,
                m.ApplicableOptionKind,
                m.OptionLinks.Count,
                m.SortOrder,
                m.IsAvailable,
                m.IsFeatured,
                m.IsDeleted)).ToList()
        };
    }

    /// <inheritdoc />
    public async Task<Result<MenuItemEditViewModel>> GetItemForEditAsync(
        int? id,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<AdminMenuCategoryRow> categories = await GetCategoriesAsync(cancellationToken);
        List<MenuItemOption> allOptions = await _db.MenuItemOptions
            .AsNoTracking()
            .OrderBy(o => o.OptionType)
            .ThenBy(o => o.SortOrder)
            .ToListAsync(cancellationToken);

        if (id is null or <= 0)
        {
            return Result<MenuItemEditViewModel>.Success(new MenuItemEditViewModel
            {
                CategoryId = categories.FirstOrDefault()?.Id ?? 0,
                PrepMinutes = 15,
                IsAvailable = true,
                SortOrder = 1,
                Categories = categories,
                Options = BuildOptionSelectionList(allOptions, new Dictionary<int, MenuItemOptionLink>())
            });
        }

        MenuItem? item = await _db.MenuItems
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Include(m => m.OptionLinks)
            .FirstOrDefaultAsync(m => m.Id == id.Value, cancellationToken);

        if (item is null)
        {
            return Result<MenuItemEditViewModel>.NotFound("Menu item not found.");
        }

        Dictionary<int, MenuItemOptionLink> existingLinks = item.OptionLinks
            .ToDictionary(l => l.MenuItemOptionId);

        return Result<MenuItemEditViewModel>.Success(new MenuItemEditViewModel
        {
            Id = item.Id,
            CategoryId = item.CategoryId,
            Slug = item.Slug,
            NameEn = item.NameEn,
            NameAz = item.NameAz,
            DescriptionEn = item.DescriptionEn,
            DescriptionAz = item.DescriptionAz,
            ImageUnsplashId = item.ImageUnsplashId,
            PrepMinutes = item.PrepMinutes,
            PriceUsd = item.PriceUsd,
            PriceAzn = item.PriceAzn,
            IsVegetarian = item.DietTags.HasFlag(DietTags.Vegetarian),
            IsSpicy = item.DietTags.HasFlag(DietTags.Spicy),
            IsGlutenFree = item.DietTags.HasFlag(DietTags.GlutenFree),
            IsAvailable = item.IsAvailable,
            IsFeatured = item.IsFeatured,
            SortOrder = item.SortOrder,
            ApplicableOptionKind = item.ApplicableOptionKind,
            Categories = categories,
            Options = BuildOptionSelectionList(allOptions, existingLinks)
        });
    }

    /// <inheritdoc />
    public async Task<Result<int>> SaveItemAsync(
        MenuItemEditViewModel model,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(model);

        string normalizedSlug = model.Slug.Trim().ToLowerInvariant();
        bool slugExists = await _db.MenuItems
            .AnyAsync(m => m.Slug.ToLower() == normalizedSlug && m.Id != model.Id, cancellationToken);

        if (slugExists)
        {
            return Result<int>.ValidationFailure(nameof(model.Slug), $"Active menu slug '{normalizedSlug}' is already in use.");
        }

        MenuCategory? category = await _db.MenuCategories
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == model.CategoryId, cancellationToken);
        if (category is null)
        {
            return Result<int>.ValidationFailure(nameof(model.CategoryId), "Selected menu category does not exist.");
        }

        MenuItem entity;
        if (model.Id > 0)
        {
            MenuItem? existing = await _db.MenuItems
                .IgnoreQueryFilters()
                .Include(m => m.OptionLinks)
                .FirstOrDefaultAsync(m => m.Id == model.Id, cancellationToken);

            if (existing is null)
            {
                return Result<int>.NotFound("Menu item not found.");
            }

            entity = existing;
        }
        else
        {
            entity = new MenuItem();
            _db.MenuItems.Add(entity);
        }

        DietTags tags = DietTags.None;
        if (model.IsVegetarian) tags |= DietTags.Vegetarian;
        if (model.IsSpicy) tags |= DietTags.Spicy;
        if (model.IsGlutenFree) tags |= DietTags.GlutenFree;

        entity.CategoryId = model.CategoryId;
        entity.Slug = normalizedSlug;
        entity.NameEn = model.NameEn.Trim();
        entity.NameAz = model.NameAz.Trim();
        entity.DescriptionEn = model.DescriptionEn.Trim();
        entity.DescriptionAz = model.DescriptionAz.Trim();
        entity.ImageUnsplashId = (model.ImageUnsplashId ?? string.Empty).Trim();
        entity.PrepMinutes = model.PrepMinutes;
        entity.PriceUsd = model.PriceUsd;
        entity.PriceAzn = model.PriceAzn;
        entity.DietTags = tags;
        entity.IsAvailable = model.IsAvailable;
        entity.IsFeatured = model.IsFeatured;
        entity.SortOrder = model.SortOrder;
        entity.ApplicableOptionKind = model.ApplicableOptionKind;
        entity.NormalizedSearchText = SearchTextBuilder.Build(entity, category);

        SyncOptionLinks(entity, model.Options);

        await _db.SaveChangesAsync(cancellationToken);
        return Result<int>.Success(entity.Id);
    }

    /// <inheritdoc />
    public async Task<Result<bool>> ToggleItemAvailabilityAsync(int id, CancellationToken cancellationToken = default)
    {
        MenuItem? item = await _db.MenuItems.FirstOrDefaultAsync(m => m.Id == id, cancellationToken);
        if (item is null)
        {
            return Result<bool>.NotFound("Menu item not found.");
        }

        item.IsAvailable = !item.IsAvailable;
        await _db.SaveChangesAsync(cancellationToken);
        return Result<bool>.Success(item.IsAvailable);
    }

    /// <inheritdoc />
    public async Task<Result> SoftDeleteItemAsync(int id, CancellationToken cancellationToken = default)
    {
        MenuItem? item = await _db.MenuItems.FirstOrDefaultAsync(m => m.Id == id, cancellationToken);
        if (item is null)
        {
            return Result.NotFound("Menu item not found.");
        }

        item.IsDeleted = true;
        await _db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result> RestoreItemAsync(int id, CancellationToken cancellationToken = default)
    {
        MenuItem? item = await _db.MenuItems
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(m => m.Id == id, cancellationToken);

        if (item is null)
        {
            return Result.NotFound("Menu item not found.");
        }

        bool slugTakenByActive = await _db.MenuItems
            .AnyAsync(m => m.Slug.ToLower() == item.Slug.ToLower() && m.Id != item.Id, cancellationToken);

        if (slugTakenByActive)
        {
            return Result.Conflict($"Cannot restore '{item.NameEn}' because another active dish uses slug '{item.Slug}'.");
        }

        item.IsDeleted = false;
        item.DeletedAtUtc = null;
        await _db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    private static List<MenuItemOptionSelectionModel> BuildOptionSelectionList(
        IEnumerable<MenuItemOption> allOptions,
        IReadOnlyDictionary<int, MenuItemOptionLink> existingLinks)
    {
        return allOptions
            .Select(o =>
            {
                existingLinks.TryGetValue(o.Id, out MenuItemOptionLink? link);
                return new MenuItemOptionSelectionModel
                {
                    OptionId = o.Id,
                    Code = o.Code,
                    NameEn = o.NameEn,
                    NameAz = o.NameAz,
                    OptionType = o.OptionType,
                    Applicability = o.Applicability,
                    ExtraPriceUsd = o.ExtraPriceUsd,
                    ExtraPriceAzn = o.ExtraPriceAzn,
                    IsSelected = link is not null,
                    IsDefault = link?.IsDefault ?? false,
                    SortOrder = link?.SortOrder ?? o.SortOrder
                };
            })
            .ToList();
    }

    private void SyncOptionLinks(MenuItem entity, IReadOnlyList<MenuItemOptionSelectionModel> submittedOptions)
    {
        Dictionary<int, MenuItemOptionSelectionModel> selectedMap = submittedOptions
            .Where(o => o.IsSelected)
            .GroupBy(o => o.OptionId)
            .ToDictionary(g => g.Key, g => g.First());

        List<MenuItemOptionLink> toRemove = entity.OptionLinks
            .Where(existing => !selectedMap.ContainsKey(existing.MenuItemOptionId))
            .ToList();

        foreach (MenuItemOptionLink removed in toRemove)
        {
            entity.OptionLinks.Remove(removed);
            _db.MenuItemOptionLinks.Remove(removed);
        }

        foreach (MenuItemOptionSelectionModel selected in selectedMap.Values)
        {
            MenuItemOptionLink? existing = entity.OptionLinks
                .FirstOrDefault(l => l.MenuItemOptionId == selected.OptionId);

            if (existing is not null)
            {
                existing.IsDefault = selected.IsDefault;
                existing.SortOrder = selected.SortOrder;
            }
            else
            {
                entity.OptionLinks.Add(new MenuItemOptionLink
                {
                    MenuItemOptionId = selected.OptionId,
                    IsDefault = selected.IsDefault,
                    SortOrder = selected.SortOrder
                });
            }
        }
    }
}
