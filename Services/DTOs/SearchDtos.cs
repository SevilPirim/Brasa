// File: Services/DTOs/SearchDtos.cs
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc;

namespace Brasa.Services.DTOs;

/// <summary>
/// Ordering mode supported by <c>GET /api/search</c>.
/// </summary>
public enum SearchSortOption
{
    /// <summary>Rank by field relevance score (name &gt; tag &gt; category &gt; description, with prefix bonus).</summary>
    Relevance = 0,

    /// <summary>Lowest localized price first.</summary>
    PriceAsc = 1,

    /// <summary>Highest localized price first.</summary>
    PriceDesc = 2,

    /// <summary>Shortest kitchen preparation time first.</summary>
    Fastest = 3
}

/// <summary>
/// Canonical field names used in <see cref="SearchResultItemDto.MatchedIn"/>.
/// </summary>
public static class SearchMatchField
{
    /// <summary>Matched in dish name or slug.</summary>
    public const string Name = "name";

    /// <summary>Matched in dietary tags.</summary>
    public const string Tag = "tag";

    /// <summary>Matched in category name.</summary>
    public const string Category = "category";

    /// <summary>Matched in dish description.</summary>
    public const string Description = "description";
}

/// <summary>
/// Query parameters for bilingual menu search (<c>GET /api/search</c>).
/// </summary>
public sealed record SearchRequest
{
    /// <summary>
    /// Search phrase (2 to 60 characters, supports Azerbaijani or diacritic-free ASCII such as <c>tustulenmis</c>).
    /// </summary>
    /// <example>tustulenmis ribeye</example>
    [FromQuery(Name = "q")]
    public string Q { get; init; } = string.Empty;

    /// <summary>Optional response language and currency (<c>en</c> or <c>az</c>).</summary>
    /// <example>az</example>
    [FromQuery(Name = "lang")]
    public string? Lang { get; init; }

    /// <summary>Optional category slug, numeric category ID, or category name filter.</summary>
    /// <example>from-the-fire</example>
    [FromQuery(Name = "category")]
    public string? Category { get; init; }

    /// <summary>Filter to vegetarian dishes when true.</summary>
    /// <example>false</example>
    [FromQuery(Name = "vegetarian")]
    public bool Vegetarian { get; init; }

    /// <summary>Filter to spicy dishes when true.</summary>
    /// <example>false</example>
    [FromQuery(Name = "spicy")]
    public bool Spicy { get; init; }

    /// <summary>Filter to gluten-free dishes when true.</summary>
    /// <example>false</example>
    [FromQuery(Name = "glutenFree")]
    public bool GlutenFree { get; init; }

    /// <summary>Maximum price in the currency of <see cref="Lang"/> (USD for EN, AZN for AZ).</summary>
    /// <example>90.00</example>
    [FromQuery(Name = "maxPrice")]
    public decimal? MaxPrice { get; init; }

    /// <summary>Result ordering: <c>relevance</c>, <c>priceAsc</c>, <c>priceDesc</c>, or <c>fastest</c>.</summary>
    /// <example>relevance</example>
    [FromQuery(Name = "sort")]
    public SearchSortOption Sort { get; init; } = SearchSortOption.Relevance;

    /// <summary>Maximum items returned per request (1 to 30, default 12).</summary>
    /// <example>12</example>
    [FromQuery(Name = "take")]
    public int Take { get; init; } = 12;
}

/// <summary>
/// Matched dish item returned by <c>GET /api/search</c>.
/// </summary>
public sealed record SearchResultItemDto(
    int Id,
    string Slug,
    string Name,
    string Description,
    int CategoryId,
    string CategoryName,
    string ImageUrl,
    decimal Price,
    string CurrencySymbol,
    int PrepMinutes,
    IReadOnlyList<string> DietTags,
    bool IsAvailable,
    string MatchedIn);

/// <summary>
/// Popular fallback dish returned when a search query matches zero dishes.
/// </summary>
public sealed record SearchSuggestionDishDto(
    int Id,
    string Slug,
    string Name,
    int CategoryId,
    string CategoryName,
    string ImageUrl,
    decimal Price,
    string CurrencySymbol,
    int PrepMinutes,
    IReadOnlyList<string> DietTags,
    bool IsAvailable);

/// <summary>
/// Category match count facet calculated for the current query.
/// </summary>
public sealed record SearchCategoryFacetDto(
    int Id,
    string Name,
    int Count);

/// <summary>
/// Complete search payload with ranked matches, category facets, and zero-match popular suggestions.
/// </summary>
public sealed record SearchResponse(
    string Query,
    int Total,
    IReadOnlyList<SearchResultItemDto> Items,
    IReadOnlyList<SearchSuggestionDishDto> Suggestions,
    IReadOnlyList<SearchCategoryFacetDto> Categories);

/// <summary>
/// Lightweight autocomplete suggestion returned by <c>GET /api/search/suggest</c> (no description).
/// </summary>
public sealed record SearchAutocompleteItemDto(
    int Id,
    string Slug,
    string Name,
    string CategoryName,
    decimal Price,
    string CurrencySymbol);

/// <summary>
/// Autocomplete response envelope returning up to 6 lightweight dish matches.
/// </summary>
public sealed record SearchSuggestResponse(
    string Query,
    IReadOnlyList<SearchAutocompleteItemDto> Items);
