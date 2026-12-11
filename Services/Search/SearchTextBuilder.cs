// File: Services/Search/SearchTextBuilder.cs
using System;
using System.Collections.Generic;
using Brasa.Domain.Entities;
using Brasa.Domain.Enums;

namespace Brasa.Services.Search;

/// <summary>
/// Builds stored search text (<see cref="MenuItem.NormalizedSearchText"/>) and dietary tag keyword expansions
/// from menu item metadata, parent category names, and dietary flags.
/// </summary>
public static class SearchTextBuilder
{
    /// <summary>Maximum column length configured for <see cref="MenuItem.NormalizedSearchText"/>.</summary>
    public const int MaxLength = 2000;

    /// <summary>
    /// Builds a normalized composite search string combining EN/AZ dish names, EN/AZ descriptions,
    /// parent category names, slug, and bilingual dietary tag keywords.
    /// </summary>
    public static string Build(MenuItem item, MenuCategory? category = null)
    {
        ArgumentNullException.ThrowIfNull(item);

        MenuCategory? effectiveCategory = category ?? item.Category;
        var parts = new List<string>(9)
        {
            item.Slug,
            item.NameEn,
            item.NameAz,
            item.DescriptionEn,
            item.DescriptionAz
        };

        if (effectiveCategory is not null)
        {
            parts.Add(effectiveCategory.NameEn);
            parts.Add(effectiveCategory.NameAz);
            parts.Add(effectiveCategory.Slug);
        }

        string tagWords = BuildDietTagSearchText(item.DietTags);
        if (!string.IsNullOrWhiteSpace(tagWords))
        {
            parts.Add(tagWords);
        }

        string normalized = TextNormalizer.Normalize(string.Join(' ', parts));
        return normalized.Length <= MaxLength ? normalized : normalized[..MaxLength].TrimEnd();
    }

    /// <summary>
    /// Expands <see cref="DietTags"/> into bilingual keywords indexed by search.
    /// </summary>
    public static string BuildDietTagSearchText(DietTags dietTags)
    {
        if (dietTags == DietTags.None)
        {
            return string.Empty;
        }

        var words = new List<string>(3);
        if (dietTags.HasFlag(DietTags.Vegetarian))
        {
            words.Add("vegetarian veg vegeterian");
        }

        if (dietTags.HasFlag(DietTags.Spicy))
        {
            words.Add("spicy aci biber");
        }

        if (dietTags.HasFlag(DietTags.GlutenFree))
        {
            words.Add("glutenfree gluten-free qlutensiz");
        }

        return string.Join(' ', words);
    }

    /// <summary>
    /// Returns string names of active dietary flags on a menu item.
    /// </summary>
    public static IReadOnlyList<string> GetDietTagNames(DietTags dietTags)
    {
        if (dietTags == DietTags.None)
        {
            return Array.Empty<string>();
        }

        var tags = new List<string>(3);
        if (dietTags.HasFlag(DietTags.Vegetarian))
        {
            tags.Add(nameof(DietTags.Vegetarian));
        }

        if (dietTags.HasFlag(DietTags.Spicy))
        {
            tags.Add(nameof(DietTags.Spicy));
        }

        if (dietTags.HasFlag(DietTags.GlutenFree))
        {
            tags.Add(nameof(DietTags.GlutenFree));
        }

        return tags;
    }
}
