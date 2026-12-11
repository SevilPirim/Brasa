// File: Controllers/Api/SearchController.cs
using System.Threading;
using System.Threading.Tasks;
using Brasa.Infrastructure.Extensions;
using Brasa.Services.DTOs;
using Brasa.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Brasa.Controllers.Api;

/// <summary>
/// Public diacritic-insensitive menu search and autocomplete endpoints supporting English and Azerbaijani queries.
/// </summary>
[Route("api/search")]
[ApiExplorerSettings(GroupName = "Public")]
[AllowAnonymous]
[EnableRateLimiting(WebApplicationBuilderExtensions.PublicGetRateLimitPolicy)]
public sealed class SearchController : BrasaApiControllerBase
{
    private readonly ISearchService _searchService;

    /// <summary>
    /// Initializes a new <see cref="SearchController"/>.
    /// </summary>
    public SearchController(ISearchService searchService, ILocalizationService localization)
        : base(localization)
    {
        _searchService = searchService;
    }

    /// <summary>
    /// Searches menu items with Azerbaijani/English diacritic-insensitive tokenized AND matching,
    /// field-weighted relevance scoring, dietary/category/price filtering, and popular zero-match suggestions.
    /// </summary>
    /// <remarks>
    /// Sample queries:
    /// - AZ (diacritic-free): <c>GET /api/search?q=tustulenmis&amp;lang=az</c>
    /// - EN with filters: <c>GET /api/search?q=ribeye&amp;category=from-the-fire&amp;maxPrice=60&amp;sort=relevance&amp;lang=en</c>
    /// </remarks>
    [HttpGet]
    [ResponseCache(Duration = 15, Location = ResponseCacheLocation.Any, VaryByQueryKeys = new[] { "*" })]
    [ProducesResponseType(typeof(SearchResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Search(
        [FromQuery] SearchRequest request,
        CancellationToken cancellationToken = default) =>
        FromResult(await _searchService.SearchAsync(
            request,
            ResolveLanguage(request.Lang),
            cancellationToken));

    /// <summary>
    /// Lightweight autocomplete endpoint returning up to 6 matching dish names without descriptions.
    /// </summary>
    /// <param name="q">Partial dish name query (for example <c>tustu</c> or <c>rib</c>).</param>
    /// <param name="lang">Optional response language and currency (<c>en</c> or <c>az</c>).</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    [HttpGet("suggest")]
    [ResponseCache(Duration = 15, Location = ResponseCacheLocation.Any, VaryByQueryKeys = new[] { "*" })]
    [ProducesResponseType(typeof(SearchSuggestResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Suggest(
        [FromQuery] string? q = null,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        FromResult(await _searchService.SuggestAsync(
            q,
            ResolveLanguage(lang),
            cancellationToken));
}
