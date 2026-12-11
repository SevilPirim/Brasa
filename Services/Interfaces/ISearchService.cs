// File: Services/Interfaces/ISearchService.cs
using System.Threading;
using System.Threading.Tasks;
using Brasa.Domain.Enums;
using Brasa.Services.Common;
using Brasa.Services.DTOs;

namespace Brasa.Services.Interfaces;

/// <summary>
/// Provides fast diacritic-insensitive bilingual menu search and lightweight autocomplete suggestions.
/// </summary>
public interface ISearchService
{
    /// <summary>
    /// Searches active menu dishes using normalized tokenized AND matching, field-weighted relevance scoring,
    /// category/diet/price filters, and popular zero-match fallback suggestions.
    /// </summary>
    Task<Result<SearchResponse>> SearchAsync(
        SearchRequest request,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns up to 6 lightweight dish name matches ordered for instant autocomplete without descriptions.
    /// </summary>
    Task<Result<SearchSuggestResponse>> SuggestAsync(
        string? q,
        Language language,
        CancellationToken cancellationToken = default);
}
