// File: Services/DTOs/MenuDtos.cs
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Brasa.Domain.Enums;

namespace Brasa.Services.DTOs;

/// <summary>
/// Query criteria for filtering the public menu catalog.
/// </summary>
public sealed record MenuFilterRequest
{
    /// <summary>Optional category slug filter (e.g., "starters", "from-the-fire").</summary>
    [MaxLength(50)]
    public string? CategorySlug { get; init; }

    /// <summary>When true, restricts results to vegetarian items.</summary>
    public bool Vegetarian { get; init; }

    /// <summary>When true, restricts results to spicy items.</summary>
    public bool Spicy { get; init; }

    /// <summary>When true, restricts results to gluten-free items.</summary>
    public bool GlutenFree { get; init; }

    /// <summary>Optional search term matched against dish names and descriptions.</summary>
    [MaxLength(100)]
    public string? Search { get; init; }

    /// <summary>Whether currently unavailable items are included in the response.</summary>
    public bool IncludeUnavailable { get; init; }
}

/// <summary>
/// Localized menu category projection.
/// </summary>
public sealed record MenuCategoryDto(
    int Id,
    string Slug,
    string Name,
    string NameEn,
    string NameAz,
    string? Description,
    string IconKey,
    int SortOrder,
    int ItemCount);

/// <summary>
/// Localized customization option projection attached to a dish.
/// </summary>
public sealed record MenuItemOptionDto(
    int Id,
    string Code,
    string Name,
    string NameEn,
    string NameAz,
    OptionType OptionType,
    OptionApplicability Applicability,
    decimal ExtraPrice,
    string FormattedExtraPrice,
    decimal ExtraPriceUsd,
    decimal ExtraPriceAzn,
    bool IsRequired,
    bool IsDefault,
    int SortOrder);

/// <summary>
/// Localized menu item summary used in menu grids and filtered views.
/// </summary>
public sealed record MenuItemSummaryDto(
    int Id,
    int CategoryId,
    string CategorySlug,
    string CategoryName,
    string Slug,
    string Name,
    string NameEn,
    string NameAz,
    string Description,
    string DescriptionEn,
    string DescriptionAz,
    string ImageUnsplashId,
    string ImageUrl,
    int PrepMinutes,
    DietTags DietTags,
    bool IsVegetarian,
    bool IsSpicy,
    bool IsGlutenFree,
    decimal Price,
    string FormattedPrice,
    decimal PriceUsd,
    decimal PriceAzn,
    bool IsAvailable,
    bool IsFeatured,
    int SortOrder,
    OptionApplicability? ApplicableOptionKind,
    bool HasOptions);

/// <summary>
/// Full dish detail payload including all available customization options.
/// </summary>
public sealed record MenuItemDetailDto(
    int Id,
    int CategoryId,
    string CategorySlug,
    string CategoryName,
    string Slug,
    string Name,
    string NameEn,
    string NameAz,
    string Description,
    string DescriptionEn,
    string DescriptionAz,
    string ImageUnsplashId,
    string ImageUrl,
    int PrepMinutes,
    DietTags DietTags,
    bool IsVegetarian,
    bool IsSpicy,
    bool IsGlutenFree,
    decimal Price,
    string FormattedPrice,
    decimal PriceUsd,
    decimal PriceAzn,
    bool IsAvailable,
    bool IsFeatured,
    int SortOrder,
    OptionApplicability? ApplicableOptionKind,
    IReadOnlyList<MenuItemOptionDto> Options);

/// <summary>
/// Combined menu categories and filtered items response.
/// </summary>
public sealed record MenuResponseDto(
    Language Language,
    IReadOnlyList<MenuCategoryDto> Categories,
    IReadOnlyList<MenuItemSummaryDto> Items);
