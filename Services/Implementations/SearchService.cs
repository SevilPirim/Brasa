// File: Services/Implementations/SearchService.cs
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
/// Implements diacritic-insensitive bilingual menu search with tokenized AND matching,
/// field-weighted scoring (<c>name &gt; tag &gt; category &gt; description</c>), category facets,
/// zero-match popular suggestions, and ultra-lightweight autocomplete.
/// </summary>
public sealed class SearchService : ISearchService
{
    private const int AutocompleteMaxItems = 6;
    private const int ZeroMatchSuggestionsLimit = 5;

    private readonly BrasaDbContext _db;
    private readonly IRequestValidator<SearchRequest> _validator;
    private readonly ILocalizationService _localization;

    /// <summary>
    /// Initializes a new <see cref="SearchService"/>.
    /// </summary>
    public SearchService(
        BrasaDbContext db,
        IRequestValidator<SearchRequest> validator,
        ILocalizationService localization)
    {
        _db = db;
        _validator = validator;
        _localization = localization;
    }

    /// <inheritdoc />
    public async Task<Result<SearchResponse>> SearchAsync(
        SearchRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        Language effectiveLanguage = string.IsNullOrWhiteSpace(request.Lang)
            ? language
            : _localization.ParseLanguage(request.Lang, language);

        ValidationSummary validation = await _validator.ValidateAsync(request, effectiveLanguage, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<SearchResponse>.ValidationFailure(
                validation.ToDictionary(),
                validation.GetSummaryMessage(effectiveLanguage));
        }

        string trimmedQuery = request.Q.Trim();
        string normalizedQuery = TextNormalizer.Normalize(trimmedQuery);
        IReadOnlyList<string> queryTokens = TextNormalizer.TokenizeDistinct(trimmedQuery);
        string currencySymbol = effectiveLanguage == Language.Az ? "₼" : "$";

        IQueryable<MenuItem> query = _db.MenuItems
            .AsNoTracking()
            .Include(m => m.Category)
            .Where(m => m.Category != null && m.Category.IsActive);

        if (request.Vegetarian)
        {
            query = query.Where(m => m.DietTags.HasFlag(DietTags.Vegetarian));
        }

        if (request.Spicy)
        {
            query = query.Where(m => m.DietTags.HasFlag(DietTags.Spicy));
        }

        if (request.GlutenFree)
        {
            query = query.Where(m => m.DietTags.HasFlag(DietTags.GlutenFree));
        }

        if (request.MaxPrice.HasValue)
        {
            decimal maxPrice = request.MaxPrice.Value;
            query = effectiveLanguage == Language.Az
                ? query.Where(m => m.PriceAzn <= maxPrice)
                : query.Where(m => m.PriceUsd <= maxPrice);
        }

        foreach (string token in queryTokens)
        {
            string t = token;
            query = query.Where(m => m.NormalizedSearchText.Contains(t));
        }

        List<MenuItem> candidates = await query.ToListAsync(cancellationToken);

        var scoredMatches = new List<ScoredMenuItem>(candidates.Count);
        foreach (MenuItem candidate in candidates)
        {
            ScoredMenuItem? scored = EvaluateAndScore(candidate, normalizedQuery, queryTokens, effectiveLanguage);
            if (scored is not null)
            {
                scoredMatches.Add(scored);
            }
        }

        List<SearchCategoryFacetDto> categoryFacets = scoredMatches
            .Where(x => x.Item.Category is not null)
            .GroupBy(x => x.Item.Category!)
            .OrderBy(g => g.Key.SortOrder)
            .ThenBy(g => g.Key.Id)
            .Select(g => new SearchCategoryFacetDto(
                g.Key.Id,
                g.Key.GetName(effectiveLanguage),
                g.Count()))
            .ToList();

        IEnumerable<ScoredMenuItem> filteredMatches = scoredMatches;
        if (!string.IsNullOrWhiteSpace(request.Category))
        {
            string categoryFilter = request.Category.Trim();
            string normalizedCategoryFilter = TextNormalizer.Normalize(categoryFilter);
            bool hasNumericId = int.TryParse(categoryFilter, out int targetCategoryId);

            filteredMatches = scoredMatches.Where(x =>
            {
                MenuCategory? cat = x.Item.Category;
                if (cat is null)
                {
                    return false;
                }

                if (hasNumericId && cat.Id == targetCategoryId)
                {
                    return true;
                }

                if (string.Equals(cat.Slug, categoryFilter, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }

                return TextNormalizer.Normalize(cat.NameEn) == normalizedCategoryFilter ||
                       TextNormalizer.Normalize(cat.NameAz) == normalizedCategoryFilter;
            });
        }

        List<ScoredMenuItem> matchedList = filteredMatches.ToList();
        int total = matchedList.Count;

        IEnumerable<ScoredMenuItem> ordered = request.Sort switch
        {
            SearchSortOption.PriceAsc => matchedList
                .OrderBy(x => x.LocalizedPrice)
                .ThenByDescending(x => x.Score)
                .ThenBy(x => x.Item.SortOrder)
                .ThenBy(x => x.Item.Id),

            SearchSortOption.PriceDesc => matchedList
                .OrderByDescending(x => x.LocalizedPrice)
                .ThenByDescending(x => x.Score)
                .ThenBy(x => x.Item.SortOrder)
                .ThenBy(x => x.Item.Id),

            SearchSortOption.Fastest => matchedList
                .OrderBy(x => x.Item.PrepMinutes)
                .ThenByDescending(x => x.Score)
                .ThenBy(x => x.Item.SortOrder)
                .ThenBy(x => x.Item.Id),

            _ => matchedList
                .OrderByDescending(x => x.Score)
                .ThenByDescending(x => x.Item.IsAvailable)
                .ThenByDescending(x => x.Item.IsFeatured)
                .ThenBy(x => x.Item.SortOrder)
                .ThenBy(x => x.Item.Id)
        };

        List<SearchResultItemDto> items = ordered
            .Take(request.Take)
            .Select(x => new SearchResultItemDto(
                x.Item.Id,
                x.Item.Slug,
                x.Item.GetName(effectiveLanguage),
                x.Item.GetDescription(effectiveLanguage),
                x.Item.CategoryId,
                x.Item.Category?.GetName(effectiveLanguage) ?? string.Empty,
                x.Item.ImageUrl,
                x.LocalizedPrice,
                currencySymbol,
                x.Item.PrepMinutes,
                SearchTextBuilder.GetDietTagNames(x.Item.DietTags),
                x.Item.IsAvailable,
                x.MatchedIn))
            .ToList();

        IReadOnlyList<SearchSuggestionDishDto> suggestions = total == 0
            ? await LoadPopularSuggestionsAsync(effectiveLanguage, currencySymbol, cancellationToken)
            : Array.Empty<SearchSuggestionDishDto>();

        return Result<SearchResponse>.Success(new SearchResponse(
            trimmedQuery,
            total,
            items,
            suggestions,
            categoryFacets));
    }

    /// <inheritdoc />
    public async Task<Result<SearchSuggestResponse>> SuggestAsync(
        string? q,
        Language language,
        CancellationToken cancellationToken = default)
    {
        string trimmed = q?.Trim() ?? string.Empty;
        if (trimmed.Length > 60)
        {
            return Result<SearchSuggestResponse>.ValidationFailure(
                "q",
                LocalizedText.Pick(
                    "Search query cannot exceed 60 characters.",
                    "Axtarış sorğusu 60 simvoldan artıq ola bilməz.",
                    language));
        }

        IReadOnlyList<string> queryTokens = TextNormalizer.TokenizeDistinct(trimmed);
        if (queryTokens.Count == 0)
        {
            return Result<SearchSuggestResponse>.Success(
                new SearchSuggestResponse(trimmed, Array.Empty<SearchAutocompleteItemDto>()));
        }

        string normalizedQuery = TextNormalizer.Normalize(trimmed);
        string currencySymbol = language == Language.Az ? "₼" : "$";

        IQueryable<MenuItem> query = _db.MenuItems
            .AsNoTracking()
            .Where(m => m.IsAvailable && m.Category != null && m.Category.IsActive);

        foreach (string token in queryTokens)
        {
            string t = token;
            query = query.Where(m => m.NormalizedSearchText.Contains(t));
        }

        // Light projection intentionally omitting description fields for fast autocomplete (< 5 ms).
        List<SuggestProjection> candidates = await query
            .Select(m => new SuggestProjection(
                m.Id,
                m.Slug,
                m.NameEn,
                m.NameAz,
                m.Category != null ? m.Category.NameEn : string.Empty,
                m.Category != null ? m.Category.NameAz : string.Empty,
                m.PriceUsd,
                m.PriceAzn,
                m.IsFeatured,
                m.SortOrder))
            .ToListAsync(cancellationToken);

        List<SearchAutocompleteItemDto> suggestions = candidates
            .Select(c => ScoreSuggestion(c, normalizedQuery, queryTokens, language))
            .Where(x => x.Score > 0)
            .OrderByDescending(x => x.Score)
            .ThenByDescending(x => x.Item.IsFeatured)
            .ThenBy(x => x.Item.SortOrder)
            .ThenBy(x => x.Item.Id)
            .Take(AutocompleteMaxItems)
            .Select(x => new SearchAutocompleteItemDto(
                x.Item.Id,
                x.Item.Slug,
                language == Language.Az ? x.Item.NameAz : x.Item.NameEn,
                language == Language.Az ? x.Item.CategoryNameAz : x.Item.CategoryNameEn,
                language == Language.Az ? x.Item.PriceAzn : x.Item.PriceUsd,
                currencySymbol))
            .ToList();

        return Result<SearchSuggestResponse>.Success(new SearchSuggestResponse(trimmed, suggestions));
    }

    private async Task<IReadOnlyList<SearchSuggestionDishDto>> LoadPopularSuggestionsAsync(
        Language language,
        string currencySymbol,
        CancellationToken cancellationToken)
    {
        List<MenuItem> popular = await _db.MenuItems
            .AsNoTracking()
            .Include(m => m.Category)
            .Where(m => m.IsAvailable && m.Category != null && m.Category.IsActive)
            .OrderByDescending(m => m.OrderItems.Count(oi => !oi.IsGiftCard))
            .ThenByDescending(m => m.IsFeatured)
            .ThenBy(m => m.Category!.SortOrder)
            .ThenBy(m => m.SortOrder)
            .Take(ZeroMatchSuggestionsLimit)
            .ToListAsync(cancellationToken);

        return popular
            .Select(m => new SearchSuggestionDishDto(
                m.Id,
                m.Slug,
                m.GetName(language),
                m.CategoryId,
                m.Category?.GetName(language) ?? string.Empty,
                m.ImageUrl,
                m.GetPrice(language),
                currencySymbol,
                m.PrepMinutes,
                SearchTextBuilder.GetDietTagNames(m.DietTags),
                m.IsAvailable))
            .ToList();
    }

    private static ScoredMenuItem? EvaluateAndScore(
        MenuItem item,
        string normalizedQuery,
        IReadOnlyList<string> queryTokens,
        Language language)
    {
        string normalizedNameEn = TextNormalizer.Normalize(item.NameEn);
        string normalizedNameAz = TextNormalizer.Normalize(item.NameAz);
        string normalizedCategoryEn = TextNormalizer.Normalize(item.Category?.NameEn);
        string normalizedCategoryAz = TextNormalizer.Normalize(item.Category?.NameAz);

        IReadOnlyList<string> nameTokensEn = TextNormalizer.Tokenize($"{item.NameEn} {item.Slug}");
        IReadOnlyList<string> nameTokensAz = TextNormalizer.Tokenize($"{item.NameAz} {item.Slug}");
        IReadOnlyList<string> allNameTokens = nameTokensEn.Concat(nameTokensAz).ToArray();
        IReadOnlyList<string> tagTokens = TextNormalizer.Tokenize(SearchTextBuilder.BuildDietTagSearchText(item.DietTags));
        IReadOnlyList<string> categoryTokens = TextNormalizer.Tokenize(
            $"{item.Category?.NameEn} {item.Category?.NameAz} {item.Category?.Slug}");
        IReadOnlyList<string> descTokens = TextNormalizer.Tokenize($"{item.DescriptionEn} {item.DescriptionAz}");

        int totalScore = 0;
        MatchRank highestField = MatchRank.None;

        foreach (string token in queryTokens)
        {
            (bool nameHit, bool nameExact) = MatchTokens(token, allNameTokens, FieldKind.Name);
            (bool tagHit, bool tagExact) = MatchTokens(token, tagTokens, FieldKind.Tag);
            (bool catHit, bool catExact) = MatchTokens(token, categoryTokens, FieldKind.Category);
            (bool descHit, bool descExact) = MatchTokens(token, descTokens, FieldKind.Description);

            if (!nameHit && !tagHit && !catHit && !descHit)
            {
                return null;
            }

            if (nameHit)
            {
                int score = nameExact ? 100 : 75;
                (bool activeNameHit, _) = MatchTokens(
                    token,
                    language == Language.Az ? nameTokensAz : nameTokensEn,
                    FieldKind.Name);
                if (activeNameHit)
                {
                    score += 5;
                }

                if (tagHit) score += 4;
                if (catHit) score += 2;
                if (descHit) score += 1;

                totalScore += score;
                highestField = UpgradeRank(highestField, MatchRank.Name);
            }
            else if (tagHit)
            {
                int score = tagExact ? 55 : 40;
                if (catHit) score += 2;
                if (descHit) score += 1;

                totalScore += score;
                highestField = UpgradeRank(highestField, MatchRank.Tag);
            }
            else if (catHit)
            {
                int score = catExact ? 35 : 25;
                if (descHit) score += 1;

                totalScore += score;
                highestField = UpgradeRank(highestField, MatchRank.Category);
            }
            else
            {
                totalScore += descExact ? 15 : 8;
                highestField = UpgradeRank(highestField, MatchRank.Description);
            }
        }

        // Prefix & full-phrase bonuses ensure starting matches surface above inner-word occurrences.
        if (normalizedNameEn.StartsWith(normalizedQuery, StringComparison.Ordinal) ||
            normalizedNameAz.StartsWith(normalizedQuery, StringComparison.Ordinal))
        {
            totalScore += 60;
        }
        else if (normalizedCategoryEn.StartsWith(normalizedQuery, StringComparison.Ordinal) ||
                 normalizedCategoryAz.StartsWith(normalizedQuery, StringComparison.Ordinal))
        {
            totalScore += 12;
        }

        if (string.Equals(normalizedNameEn, normalizedQuery, StringComparison.Ordinal) ||
            string.Equals(normalizedNameAz, normalizedQuery, StringComparison.Ordinal))
        {
            totalScore += 50;
        }

        if (item.IsAvailable)
        {
            totalScore += 3;
        }

        if (item.IsFeatured)
        {
            totalScore += 2;
        }

        string matchedIn = highestField switch
        {
            MatchRank.Name => SearchMatchField.Name,
            MatchRank.Tag => SearchMatchField.Tag,
            MatchRank.Category => SearchMatchField.Category,
            _ => SearchMatchField.Description
        };

        return new ScoredMenuItem(item, totalScore, item.GetPrice(language), matchedIn);
    }

    private static (int Score, SuggestProjection Item) ScoreSuggestion(
        SuggestProjection projection,
        string normalizedQuery,
        IReadOnlyList<string> queryTokens,
        Language language)
    {
        string nameEnNorm = TextNormalizer.Normalize(projection.NameEn);
        string nameAzNorm = TextNormalizer.Normalize(projection.NameAz);
        IReadOnlyList<string> nameTokens = TextNormalizer.Tokenize($"{projection.NameEn} {projection.NameAz} {projection.Slug}");
        IReadOnlyList<string> catTokens = TextNormalizer.Tokenize($"{projection.CategoryNameEn} {projection.CategoryNameAz}");

        int score = 0;
        foreach (string token in queryTokens)
        {
            (bool nameHit, bool nameExact) = MatchTokens(token, nameTokens, FieldKind.Name, allowSuggestPrefix: true);
            (bool catHit, bool catExact) = MatchTokens(token, catTokens, FieldKind.Category, allowSuggestPrefix: true);

            if (!nameHit && !catHit)
            {
                return (0, projection);
            }

            score += nameHit
                ? (nameExact ? 100 : 80)
                : (catExact ? 35 : 25);
        }

        if (nameEnNorm.StartsWith(normalizedQuery, StringComparison.Ordinal) ||
            nameAzNorm.StartsWith(normalizedQuery, StringComparison.Ordinal))
        {
            score += 60;
        }

        string preferredName = language == Language.Az ? nameAzNorm : nameEnNorm;
        if (preferredName.StartsWith(normalizedQuery, StringComparison.Ordinal))
        {
            score += 10;
        }

        return (score, projection);
    }

    private static (bool Matched, bool Exact) MatchTokens(
        string queryToken,
        IReadOnlyList<string> fieldTokens,
        FieldKind field,
        bool allowSuggestPrefix = false)
    {
        if (fieldTokens.Count == 0)
        {
            return (false, false);
        }

        foreach (string word in fieldTokens)
        {
            if (string.Equals(word, queryToken, StringComparison.Ordinal))
            {
                return (true, true);
            }
        }

        foreach (string word in fieldTokens)
        {
            if (!word.StartsWith(queryToken, StringComparison.Ordinal))
            {
                continue;
            }

            if (allowSuggestPrefix && (field is FieldKind.Name or FieldKind.Category))
            {
                return (true, false);
            }

            // Prevent short 2-3 char tokens like "bal" from matching unrelated long words like "balqabaq" / "balanced".
            bool prefixAllowed = queryToken.Length switch
            {
                >= 4 => true,
                3 => field == FieldKind.Description
                    ? word.Length <= queryToken.Length + 1
                    : word.Length <= 6,
                2 => field is FieldKind.Name or FieldKind.Tag && word.Length <= 4,
                _ => false
            };

            if (prefixAllowed)
            {
                return (true, false);
            }
        }

        return (false, false);
    }

    private static MatchRank UpgradeRank(MatchRank current, MatchRank candidate) =>
        candidate > current ? candidate : current;

    private enum FieldKind
    {
        Name = 0,
        Tag = 1,
        Category = 2,
        Description = 3
    }

    private enum MatchRank
    {
        None = 0,
        Description = 1,
        Category = 2,
        Tag = 3,
        Name = 4
    }

    private sealed record ScoredMenuItem(
        MenuItem Item,
        int Score,
        decimal LocalizedPrice,
        string MatchedIn);

    private sealed record SuggestProjection(
        int Id,
        string Slug,
        string NameEn,
        string NameAz,
        string CategoryNameEn,
        string CategoryNameAz,
        decimal PriceUsd,
        decimal PriceAzn,
        bool IsFeatured,
        int SortOrder);
}
