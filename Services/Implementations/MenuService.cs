// File: Services/Implementations/MenuService.cs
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
/// Implements localized menu retrieval, dietary filtering, and item option inspection.
/// </summary>
public sealed class MenuService : IMenuService
{
    private readonly BrasaDbContext _db;

    /// <summary>
    /// Initializes a new <see cref="MenuService"/>.
    /// </summary>
    public MenuService(BrasaDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<Result<MenuResponseDto>> GetMenuAsync(
        MenuFilterRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        List<MenuCategory> categories = await _db.MenuCategories
            .AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.SortOrder)
            .ToListAsync(cancellationToken);

        IQueryable<MenuItem> itemsQuery = _db.MenuItems
            .AsNoTracking()
            .Include(m => m.Category)
            .Include(m => m.OptionLinks)
                .ThenInclude(l => l.MenuItemOption)
            .Where(m => m.Category != null && m.Category.IsActive);

        if (!request.IncludeUnavailable)
        {
            itemsQuery = itemsQuery.Where(m => m.IsAvailable);
        }

        if (!string.IsNullOrWhiteSpace(request.CategorySlug))
        {
            string slug = request.CategorySlug.Trim().ToLowerInvariant();
            itemsQuery = itemsQuery.Where(m => m.Category!.Slug.ToLower() == slug);
        }

        if (request.Vegetarian)
        {
            itemsQuery = itemsQuery.Where(m => m.DietTags.HasFlag(DietTags.Vegetarian));
        }

        if (request.Spicy)
        {
            itemsQuery = itemsQuery.Where(m => m.DietTags.HasFlag(DietTags.Spicy));
        }

        if (request.GlutenFree)
        {
            itemsQuery = itemsQuery.Where(m => m.DietTags.HasFlag(DietTags.GlutenFree));
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            string term = request.Search.Trim();
            itemsQuery = itemsQuery.Where(m =>
                m.NameEn.Contains(term) ||
                m.NameAz.Contains(term) ||
                m.DescriptionEn.Contains(term) ||
                m.DescriptionAz.Contains(term));
        }

        List<MenuItem> items = await itemsQuery
            .OrderBy(m => m.Category!.SortOrder)
            .ThenBy(m => m.SortOrder)
            .ToListAsync(cancellationToken);

        Dictionary<int, int> categoryCounts = await _db.MenuItems
            .AsNoTracking()
            .Where(m => request.IncludeUnavailable || m.IsAvailable)
            .GroupBy(m => m.CategoryId)
            .Select(g => new { CategoryId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.CategoryId, x => x.Count, cancellationToken);

        List<MenuCategoryDto> categoryDtos = categories
            .Select(c => new MenuCategoryDto(
                c.Id,
                c.Slug,
                c.GetName(language),
                c.NameEn,
                c.NameAz,
                c.GetDescription(language),
                c.IconKey,
                c.SortOrder,
                categoryCounts.GetValueOrDefault(c.Id, 0)))
            .ToList();

        List<MenuItemSummaryDto> itemDtos = items
            .Select(m => MapSummary(m, language))
            .ToList();

        return Result<MenuResponseDto>.Success(new MenuResponseDto(language, categoryDtos, itemDtos));
    }

    /// <inheritdoc />
    public Task<Result<MenuItemDetailDto>> GetItemDetailsAsync(
        int id,
        Language language,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            return Task.FromResult(Result<MenuItemDetailDto>.NotFound(
                LocalizedText.Pick("Menu item not found.", "Menyu məhsulu tapılmadı.", language),
                "MENU_ITEM_NOT_FOUND"));
        }

        return GetItemDetailsCoreAsync(
            _db.MenuItems.AsNoTracking().Where(m => m.Id == id),
            language,
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<Result<MenuItemDetailDto>> GetItemDetailsBySlugAsync(
        string slug,
        Language language,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(slug))
        {
            return Task.FromResult(Result<MenuItemDetailDto>.NotFound(
                LocalizedText.Pick("Menu item not found.", "Menyu məhsulu tapılmadı.", language),
                "MENU_ITEM_NOT_FOUND"));
        }

        string normalized = slug.Trim().ToLowerInvariant();
        return GetItemDetailsCoreAsync(
            _db.MenuItems.AsNoTracking().Where(m => m.Slug.ToLower() == normalized),
            language,
            cancellationToken);
    }

    private static async Task<Result<MenuItemDetailDto>> GetItemDetailsCoreAsync(
        IQueryable<MenuItem> baseQuery,
        Language language,
        CancellationToken cancellationToken)
    {
        MenuItem? item = await baseQuery
            .Include(m => m.Category)
            .Include(m => m.OptionLinks)
                .ThenInclude(l => l.MenuItemOption)
            .FirstOrDefaultAsync(cancellationToken);

        if (item is null)
        {
            return Result<MenuItemDetailDto>.NotFound(
                LocalizedText.Pick("Menu item not found.", "Menyu məhsulu tapılmadı.", language),
                "MENU_ITEM_NOT_FOUND");
        }

        List<MenuItemOptionDto> options = item.OptionLinks
            .Where(l => l.MenuItemOption is { IsAvailable: true })
            .OrderBy(l => l.MenuItemOption!.OptionType)
            .ThenBy(l => l.SortOrder)
            .ThenBy(l => l.MenuItemOption!.SortOrder)
            .Select(l =>
            {
                MenuItemOption opt = l.MenuItemOption!;
                return new MenuItemOptionDto(
                    opt.Id,
                    opt.Code,
                    opt.GetName(language),
                    opt.NameEn,
                    opt.NameAz,
                    opt.OptionType,
                    opt.Applicability,
                    opt.GetExtraPrice(language),
                    opt.GetFormattedExtraPrice(language),
                    opt.ExtraPriceUsd,
                    opt.ExtraPriceAzn,
                    opt.IsRequired,
                    l.IsDefault,
                    l.SortOrder);
            })
            .ToList();

        var detail = new MenuItemDetailDto(
            item.Id,
            item.CategoryId,
            item.Category?.Slug ?? string.Empty,
            item.Category?.GetName(language) ?? string.Empty,
            item.Slug,
            item.GetName(language),
            item.NameEn,
            item.NameAz,
            item.GetDescription(language),
            item.DescriptionEn,
            item.DescriptionAz,
            item.ImageUnsplashId,
            item.ImageUrl,
            item.PrepMinutes,
            item.DietTags,
            item.DietTags.HasFlag(DietTags.Vegetarian),
            item.DietTags.HasFlag(DietTags.Spicy),
            item.DietTags.HasFlag(DietTags.GlutenFree),
            item.GetPrice(language),
            item.GetFormattedPrice(language),
            item.PriceUsd,
            item.PriceAzn,
            item.IsAvailable,
            item.IsFeatured,
            item.SortOrder,
            item.ApplicableOptionKind,
            options);

        return Result<MenuItemDetailDto>.Success(detail);
    }

    private static MenuItemSummaryDto MapSummary(MenuItem item, Language language)
    {
        bool hasOptions = item.OptionLinks.Any(l => l.MenuItemOption is { IsAvailable: true });

        return new MenuItemSummaryDto(
            item.Id,
            item.CategoryId,
            item.Category?.Slug ?? string.Empty,
            item.Category?.GetName(language) ?? string.Empty,
            item.Slug,
            item.GetName(language),
            item.NameEn,
            item.NameAz,
            item.GetDescription(language),
            item.DescriptionEn,
            item.DescriptionAz,
            item.ImageUnsplashId,
            item.ImageUrl,
            item.PrepMinutes,
            item.DietTags,
            item.DietTags.HasFlag(DietTags.Vegetarian),
            item.DietTags.HasFlag(DietTags.Spicy),
            item.DietTags.HasFlag(DietTags.GlutenFree),
            item.GetPrice(language),
            item.GetFormattedPrice(language),
            item.PriceUsd,
            item.PriceAzn,
            item.IsAvailable,
            item.IsFeatured,
            item.SortOrder,
            item.ApplicableOptionKind,
            hasOptions);
    }
}
