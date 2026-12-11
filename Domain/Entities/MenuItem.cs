// File: Domain/Entities/MenuItem.cs
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Brasa.Domain.Enums;

namespace Brasa.Domain.Entities;

/// <summary>
/// Individual dish or beverage offered on the BRASA menu.
/// </summary>
public class MenuItem : BaseEntity, ISoftDeletable
{
    /// <summary>Foreign key to the parent menu category.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "A valid category ID is required.")]
    public int CategoryId { get; set; }

    /// <summary>Unique domain identifier slug (e.g., burrata, ribeye).</summary>
    [Required(ErrorMessage = "Item slug is required.")]
    [MaxLength(60, ErrorMessage = "Item slug cannot exceed 60 characters.")]
    public string Slug { get; set; } = string.Empty;

    /// <summary>Dish name in English.</summary>
    [Required(ErrorMessage = "English dish name is required.")]
    [MaxLength(120, ErrorMessage = "English dish name cannot exceed 120 characters.")]
    public string NameEn { get; set; } = string.Empty;

    /// <summary>Dish name in Azerbaijani.</summary>
    [Required(ErrorMessage = "Azerbaijani dish name is required.")]
    [MaxLength(120, ErrorMessage = "Azerbaijani dish name cannot exceed 120 characters.")]
    public string NameAz { get; set; } = string.Empty;

    /// <summary>Dish description and ingredients in English.</summary>
    [Required(ErrorMessage = "English description is required.")]
    [MaxLength(600, ErrorMessage = "English description cannot exceed 600 characters.")]
    public string DescriptionEn { get; set; } = string.Empty;

    /// <summary>Dish description and ingredients in Azerbaijani.</summary>
    [Required(ErrorMessage = "Azerbaijani description is required.")]
    [MaxLength(600, ErrorMessage = "Azerbaijani description cannot exceed 600 characters.")]
    public string DescriptionAz { get; set; } = string.Empty;

    /// <summary>Unsplash photo ID segment (or full URL) used to resolve the dish photograph (empty falls back to placeholder).</summary>
    [MaxLength(300, ErrorMessage = "Image identifier cannot exceed 300 characters.")]
    public string ImageUnsplashId { get; set; } = string.Empty;

    /// <summary>Estimated preparation time in minutes.</summary>
    [Range(1, 240, ErrorMessage = "Preparation time must be between 1 and 240 minutes.")]
    public int PrepMinutes { get; set; }

    /// <summary>Bitwise dietary flags (Vegetarian, Spicy, GlutenFree).</summary>
    public DietTags DietTags { get; set; } = DietTags.None;

    /// <summary>Price in US dollars.</summary>
    [Range(typeof(decimal), "0.01", "10000.00", ErrorMessage = "USD price must be between 0.01 and 10000.00.")]
    [Column(TypeName = "decimal(18,2)")]
    public decimal PriceUsd { get; set; }

    /// <summary>Price in Azerbaijani manat.</summary>
    [Range(typeof(decimal), "0.01", "20000.00", ErrorMessage = "AZN price must be between 0.01 and 20000.00.")]
    [Column(TypeName = "decimal(18,2)")]
    public decimal PriceAzn { get; set; }

    /// <summary>Whether the dish can currently be ordered.</summary>
    public bool IsAvailable { get; set; } = true;

    /// <summary>Whether the dish is highlighted as a signature or hero dish.</summary>
    public bool IsFeatured { get; set; }

    /// <summary>Display ordering index within the category (ascending).</summary>
    [Range(0, 1000, ErrorMessage = "Sort order must be between 0 and 1000.")]
    public int SortOrder { get; set; }

    /// <summary>Option group applicability kind (Meat, Pizza, Side, or null for no options).</summary>
    public OptionApplicability? ApplicableOptionKind { get; set; }

    /// <summary>Soft-delete flag used by the global EF Core query filter.</summary>
    public bool IsDeleted { get; set; }

    /// <summary>UTC timestamp when this menu item was soft-deleted.</summary>
    public DateTime? DeletedAtUtc { get; set; }

    /// <summary>
    /// Precomputed diacritic-free lowercase searchable text combining EN/AZ dish names,
    /// descriptions, category names, slug, and dietary tag keywords.
    /// </summary>
    [MaxLength(2000, ErrorMessage = "Normalized search text cannot exceed 2000 characters.")]
    public string NormalizedSearchText { get; set; } = string.Empty;

    /// <summary>Parent category navigation.</summary>
    public MenuCategory? Category { get; set; }

    /// <summary>Many-to-many join links to applicable customization options.</summary>
    public ICollection<MenuItemOptionLink> OptionLinks { get; set; } = new List<MenuItemOptionLink>();

    /// <summary>Historical order lines referencing this menu item.</summary>
    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

    /// <summary>Gets the localized dish name.</summary>
    public string GetName(Language language) => LocalizedText.Pick(NameEn, NameAz, language);

    /// <summary>Gets the localized dish description.</summary>
    public string GetDescription(Language language) => LocalizedText.Pick(DescriptionEn, DescriptionAz, language);

    /// <summary>Gets the numeric price in the currency corresponding to the specified language.</summary>
    public decimal GetPrice(Language language) => Money.Pick(PriceUsd, PriceAzn, language);

    /// <summary>Gets the formatted price string (e.g., "$16.00" or "27.00 ₼").</summary>
    public string GetFormattedPrice(Language language) => Money.Format(PriceUsd, PriceAzn, language);

    /// <summary>Gets the full image URL resolved from <see cref="ImageUnsplashId"/> (supports HTTP/HTTPS URLs, site-relative paths, or Unsplash IDs), or empty string when unset.</summary>
    [NotMapped]
    public string ImageUrl =>
        string.IsNullOrWhiteSpace(ImageUnsplashId)
            ? string.Empty
            : ImageUnsplashId.StartsWith("http", System.StringComparison.OrdinalIgnoreCase)
              || ImageUnsplashId.StartsWith("/", System.StringComparison.Ordinal)
                ? ImageUnsplashId
                : $"https://images.unsplash.com/photo-{ImageUnsplashId}?w=900&q=80&auto=format&fit=crop";
}
