// File: Areas/Admin/Models/MenuAdminViewModels.cs
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Brasa.Domain.Enums;

namespace Brasa.Areas.Admin.Models;

/// <summary>
/// Admin menu category list item summary.
/// </summary>
public sealed record AdminMenuCategoryRow(
    int Id,
    string Slug,
    string NameEn,
    string NameAz,
    string IconKey,
    int SortOrder,
    bool IsActive,
    int ItemCount);

/// <summary>
/// Admin form model for creating or editing a <see cref="Domain.Entities.MenuCategory"/>.
/// </summary>
public sealed class MenuCategoryEditViewModel
{
    /// <summary>Entity ID (0 when creating).</summary>
    public int Id { get; set; }

    /// <summary>Unique URL slug.</summary>
    [Required(ErrorMessage = "Slug is required.")]
    [MaxLength(50, ErrorMessage = "Slug cannot exceed 50 characters.")]
    public string Slug { get; set; } = string.Empty;

    /// <summary>Category title in English.</summary>
    [Required(ErrorMessage = "English name is required.")]
    [MaxLength(100, ErrorMessage = "English name cannot exceed 100 characters.")]
    public string NameEn { get; set; } = string.Empty;

    /// <summary>Category title in Azerbaijani.</summary>
    [Required(ErrorMessage = "Azerbaijani name is required.")]
    [MaxLength(100, ErrorMessage = "Azerbaijani name cannot exceed 100 characters.")]
    public string NameAz { get; set; } = string.Empty;

    /// <summary>Optional description in English.</summary>
    [MaxLength(400, ErrorMessage = "English description cannot exceed 400 characters.")]
    public string? DescriptionEn { get; set; }

    /// <summary>Optional description in Azerbaijani.</summary>
    [MaxLength(400, ErrorMessage = "Azerbaijani description cannot exceed 400 characters.")]
    public string? DescriptionAz { get; set; }

    /// <summary>Icon identifier key.</summary>
    [Required(ErrorMessage = "Icon key is required.")]
    [MaxLength(40, ErrorMessage = "Icon key cannot exceed 40 characters.")]
    public string IconKey { get; set; } = "hearth-fire";

    /// <summary>Ascending sort order.</summary>
    [Range(0, 1000, ErrorMessage = "Sort order must be between 0 and 1000.")]
    public int SortOrder { get; set; } = 1;

    /// <summary>Whether the category is visible publicly.</summary>
    public bool IsActive { get; set; } = true;
}

/// <summary>
/// Admin list filter and items table model for <see cref="Domain.Entities.MenuItem"/>.
/// </summary>
public sealed class MenuItemListViewModel
{
    /// <summary>Selected category ID filter, if any.</summary>
    public int? CategoryId { get; init; }

    /// <summary>Search keyword filter.</summary>
    public string? Search { get; init; }

    /// <summary>Whether soft-deleted items are included.</summary>
    public bool ShowDeleted { get; init; }

    /// <summary>Categories available for filtering.</summary>
    public IReadOnlyList<AdminMenuCategoryRow> Categories { get; init; } = new List<AdminMenuCategoryRow>();

    /// <summary>Matching dish rows.</summary>
    public IReadOnlyList<AdminMenuItemRow> Items { get; init; } = new List<AdminMenuItemRow>();
}

/// <summary>
/// Admin dish table row summary.
/// </summary>
public sealed record AdminMenuItemRow(
    int Id,
    string Slug,
    string CategoryNameEn,
    string NameEn,
    string NameAz,
    string ImageUrl,
    decimal PriceUsd,
    decimal PriceAzn,
    int PrepMinutes,
    DietTags DietTags,
    OptionApplicability? ApplicableOptionKind,
    int LinkedOptionsCount,
    int SortOrder,
    bool IsAvailable,
    bool IsFeatured,
    bool IsDeleted);

/// <summary>
/// Checkbox/default binding row for assigning a <see cref="Domain.Entities.MenuItemOption"/> to a dish.
/// </summary>
public sealed class MenuItemOptionSelectionModel
{
    /// <summary>Option primary key.</summary>
    public int OptionId { get; set; }

    /// <summary>Option code.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Option English label.</summary>
    public string NameEn { get; set; } = string.Empty;

    /// <summary>Option Azerbaijani label.</summary>
    public string NameAz { get; set; } = string.Empty;

    /// <summary>Option classification.</summary>
    public OptionType OptionType { get; set; }

    /// <summary>Dish group applicability.</summary>
    public OptionApplicability Applicability { get; set; }

    /// <summary>Extra USD charge.</summary>
    public decimal ExtraPriceUsd { get; set; }

    /// <summary>Extra AZN charge.</summary>
    public decimal ExtraPriceAzn { get; set; }

    /// <summary>Whether this option is linked to the menu item.</summary>
    public bool IsSelected { get; set; }

    /// <summary>Whether this option is marked default when opening the dish modal.</summary>
    public bool IsDefault { get; set; }

    /// <summary>Display ordering index within item options.</summary>
    [Range(0, 1000)]
    public int SortOrder { get; set; }
}

/// <summary>
/// Bilingual Admin form model for creating or editing a <see cref="Domain.Entities.MenuItem"/>.
/// </summary>
public sealed class MenuItemEditViewModel
{
    /// <summary>Dish primary key (0 when creating).</summary>
    public int Id { get; set; }

    /// <summary>Parent category foreign key.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Please select a menu category.")]
    public int CategoryId { get; set; }

    /// <summary>Unique dish slug.</summary>
    [Required(ErrorMessage = "Slug is required.")]
    [MaxLength(60, ErrorMessage = "Slug cannot exceed 60 characters.")]
    public string Slug { get; set; } = string.Empty;

    /// <summary>Dish name in English.</summary>
    [Required(ErrorMessage = "English dish name is required.")]
    [MaxLength(120, ErrorMessage = "English dish name cannot exceed 120 characters.")]
    public string NameEn { get; set; } = string.Empty;

    /// <summary>Dish name in Azerbaijani.</summary>
    [Required(ErrorMessage = "Azerbaijani dish name is required.")]
    [MaxLength(120, ErrorMessage = "Azerbaijani dish name cannot exceed 120 characters.")]
    public string NameAz { get; set; } = string.Empty;

    /// <summary>Dish description in English.</summary>
    [Required(ErrorMessage = "English description is required.")]
    [MaxLength(600, ErrorMessage = "English description cannot exceed 600 characters.")]
    public string DescriptionEn { get; set; } = string.Empty;

    /// <summary>Dish description in Azerbaijani.</summary>
    [Required(ErrorMessage = "Azerbaijani description is required.")]
    [MaxLength(600, ErrorMessage = "Azerbaijani description cannot exceed 600 characters.")]
    public string DescriptionAz { get; set; } = string.Empty;

    /// <summary>Unsplash photo ID or full image URL (optional; empty falls back to placeholder).</summary>
    [MaxLength(300, ErrorMessage = "Image identifier cannot exceed 300 characters.")]
    public string ImageUnsplashId { get; set; } = string.Empty;

    /// <summary>Preparation time in minutes.</summary>
    [Range(1, 240, ErrorMessage = "Preparation time must be between 1 and 240 minutes.")]
    public int PrepMinutes { get; set; } = 15;

    /// <summary>Price in USD.</summary>
    [Range(typeof(decimal), "0.01", "10000.00", ErrorMessage = "USD price must be between 0.01 and 10000.00.")]
    public decimal PriceUsd { get; set; }

    /// <summary>Price in AZN.</summary>
    [Range(typeof(decimal), "0.01", "20000.00", ErrorMessage = "AZN price must be between 0.01 and 20000.00.")]
    public decimal PriceAzn { get; set; }

    /// <summary>Vegetarian dietary tag flag.</summary>
    public bool IsVegetarian { get; set; }

    /// <summary>Spicy dietary tag flag.</summary>
    public bool IsSpicy { get; set; }

    /// <summary>Gluten-free dietary tag flag.</summary>
    public bool IsGlutenFree { get; set; }

    /// <summary>Availability toggle.</summary>
    public bool IsAvailable { get; set; } = true;

    /// <summary>Signature / hero featured flag.</summary>
    public bool IsFeatured { get; set; }

    /// <summary>Display sort order within category.</summary>
    [Range(0, 1000, ErrorMessage = "Sort order must be between 0 and 1000.")]
    public int SortOrder { get; set; } = 1;

    /// <summary>Option applicability kind (Meat, Pizza, Side, or null).</summary>
    public OptionApplicability? ApplicableOptionKind { get; set; }

    /// <summary>Dropdown options for parent categories.</summary>
    public IReadOnlyList<AdminMenuCategoryRow> Categories { get; set; } = new List<AdminMenuCategoryRow>();

    /// <summary>Customization option link checkboxes.</summary>
    public List<MenuItemOptionSelectionModel> Options { get; set; } = new();
}
