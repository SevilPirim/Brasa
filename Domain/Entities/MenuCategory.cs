// File: Domain/Entities/MenuCategory.cs
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Brasa.Domain.Enums;

namespace Brasa.Domain.Entities;

/// <summary>
/// Top-level menu section grouping dishes (e.g., Starters, From the fire, Sea, Desserts, Drinks).
/// </summary>
public class MenuCategory : BaseEntity
{
    /// <summary>URL-friendly unique slug identifier.</summary>
    [Required(ErrorMessage = "Category slug is required.")]
    [MaxLength(50, ErrorMessage = "Category slug cannot exceed 50 characters.")]
    public string Slug { get; set; } = string.Empty;

    /// <summary>Category title in English.</summary>
    [Required(ErrorMessage = "English category name is required.")]
    [MaxLength(100, ErrorMessage = "English category name cannot exceed 100 characters.")]
    public string NameEn { get; set; } = string.Empty;

    /// <summary>Category title in Azerbaijani.</summary>
    [Required(ErrorMessage = "Azerbaijani category name is required.")]
    [MaxLength(100, ErrorMessage = "Azerbaijani category name cannot exceed 100 characters.")]
    public string NameAz { get; set; } = string.Empty;

    /// <summary>Optional subtitle or description in English.</summary>
    [MaxLength(400, ErrorMessage = "English category description cannot exceed 400 characters.")]
    public string? DescriptionEn { get; set; }

    /// <summary>Optional subtitle or description in Azerbaijani.</summary>
    [MaxLength(400, ErrorMessage = "Azerbaijani category description cannot exceed 400 characters.")]
    public string? DescriptionAz { get; set; }

    /// <summary>Display ordering index (ascending).</summary>
    [Range(0, 1000, ErrorMessage = "Sort order must be between 0 and 1000.")]
    public int SortOrder { get; set; }

    /// <summary>Icon identifier key used in UI tabs and category badges.</summary>
    [Required(ErrorMessage = "Category icon key is required.")]
    [MaxLength(40, ErrorMessage = "Category icon key cannot exceed 40 characters.")]
    public string IconKey { get; set; } = string.Empty;

    /// <summary>Whether the category is visible on the public menu.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Dishes belonging to this category.</summary>
    public ICollection<MenuItem> Items { get; set; } = new List<MenuItem>();

    /// <summary>Gets the localized category name.</summary>
    public string GetName(Language language) => LocalizedText.Pick(NameEn, NameAz, language);

    /// <summary>Gets the localized category description.</summary>
    public string? GetDescription(Language language) => LocalizedText.PickOptional(DescriptionEn, DescriptionAz, language);
}
