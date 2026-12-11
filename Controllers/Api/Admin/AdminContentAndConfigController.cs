// File: Controllers/Api/Admin/AdminContentAndConfigController.cs
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Domain.Enums;
using Brasa.Services.Common;
using Brasa.Services.DTOs;
using Brasa.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Brasa.Controllers.Api.Admin;

/// <summary>
/// Admin About CMS endpoints (<c>/api/admin/about</c>) for story copy, chef profile, and KPI statistics.
/// </summary>
[Route("api/admin/about")]
[ApiExplorerSettings(GroupName = "Admin")]
[Authorize(Policy = "AdminOnly")]
public sealed class AdminAboutController : BrasaApiControllerBase
{
    private readonly IAdminContentAndConfigApiService _contentService;

    /// <summary>
    /// Initializes a new <see cref="AdminAboutController"/>.
    /// </summary>
    public AdminAboutController(
        IAdminContentAndConfigApiService contentService,
        ILocalizationService localization)
        : base(localization)
    {
        _contentService = contentService;
    }

    /// <summary>Gets the full bilingual About section and ordered statistics.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(AdminAboutApiDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken = default) =>
        FromResult(await _contentService.GetAboutAsync(cancellationToken));

    /// <summary>Updates the About narrative paragraphs, chef highlight, and photography URLs.</summary>
    [HttpPut]
    [ProducesResponseType(typeof(AdminAboutApiDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Update(
        [FromBody] UpdateAboutSectionApiRequest request,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        FromResult(await _contentService.UpdateAboutAsync(request, ResolveLanguage(lang), cancellationToken));

    /// <summary>Adds a new About statistic card.</summary>
    [HttpPost("stats")]
    [ProducesResponseType(typeof(AdminAboutStatDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> AddStat(
        [FromBody] SaveAboutStatApiRequest request,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default)
    {
        Result<AdminAboutStatDto> result = await _contentService.AddStatAsync(
            request,
            ResolveLanguage(lang),
            cancellationToken);

        return CreatedFromResult(result, dto => $"/api/admin/about/stats/{dto.Id}");
    }

    /// <summary>Updates an existing About statistic card.</summary>
    [HttpPut("stats/{id:int}")]
    [ProducesResponseType(typeof(AdminAboutStatDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateStat(
        int id,
        [FromBody] SaveAboutStatApiRequest request,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        FromResult(await _contentService.UpdateStatAsync(id, request, ResolveLanguage(lang), cancellationToken));

    /// <summary>Removes an About statistic card.</summary>
    [HttpDelete("stats/{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteStat(
        int id,
        CancellationToken cancellationToken = default) =>
        FromResult(await _contentService.DeleteStatAsync(id, cancellationToken));

    /// <summary>Reorders About statistic cards.</summary>
    [HttpPut("stats/reorder")]
    [ProducesResponseType(typeof(IReadOnlyList<AdminAboutStatDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ReorderStats(
        [FromBody] ReorderIdsRequest request,
        CancellationToken cancellationToken = default) =>
        FromResult(await _contentService.ReorderStatsAsync(request, cancellationToken));
}

/// <summary>
/// Admin restaurant venue metadata &amp; operating hours endpoints (<c>/api/admin/restaurant-info</c>).
/// </summary>
[Route("api/admin/restaurant-info")]
[ApiExplorerSettings(GroupName = "Admin")]
[Authorize(Policy = "AdminOnly")]
public sealed class AdminRestaurantInfoController : BrasaApiControllerBase
{
    private readonly IAdminContentAndConfigApiService _contentService;

    /// <summary>
    /// Initializes a new <see cref="AdminRestaurantInfoController"/>.
    /// </summary>
    public AdminRestaurantInfoController(
        IAdminContentAndConfigApiService contentService,
        ILocalizationService localization)
        : base(localization)
    {
        _contentService = contentService;
    }

    /// <summary>Gets current bilingual venue contact details, coordinates, and opening hours.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(RestaurantInfoApiModel), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken = default) =>
        FromResult(await _contentService.GetRestaurantInfoAsync(cancellationToken));

    /// <summary>Updates bilingual venue contact details, coordinates, and opening hours.</summary>
    [HttpPut]
    [ProducesResponseType(typeof(RestaurantInfoApiModel), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Update(
        [FromBody] RestaurantInfoApiModel request,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        FromResult(await _contentService.UpdateRestaurantInfoAsync(request, ResolveLanguage(lang), cancellationToken));
}

/// <summary>
/// Admin gift card ledger and redemption management endpoints (<c>/api/admin/gift-cards</c>).
/// </summary>
[Route("api/admin/gift-cards")]
[ApiExplorerSettings(GroupName = "Admin")]
[Authorize(Policy = "AdminOnly")]
public sealed class AdminGiftCardsController : BrasaApiControllerBase
{
    private readonly IAdminContentAndConfigApiService _contentService;

    /// <summary>
    /// Initializes a new <see cref="AdminGiftCardsController"/>.
    /// </summary>
    public AdminGiftCardsController(
        IAdminContentAndConfigApiService contentService,
        ILocalizationService localization)
        : base(localization)
    {
        _contentService = contentService;
    }

    /// <summary>Lists paginated digital gift cards with optional status and search filters.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<AdminApiGiftCardDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> List(
        [FromQuery] GiftCardStatus? status = null,
        [FromQuery] string? search = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        FromResult(await _contentService.GetGiftCardsAsync(status, search, page, pageSize, cancellationToken));

    /// <summary>Updates a gift card status (Active, Redeemed, Expired) and synchronizes remaining balances.</summary>
    [HttpPut("{id:int}/status")]
    [ProducesResponseType(typeof(AdminApiGiftCardDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateStatus(
        int id,
        [FromBody] UpdateGiftCardStatusRequest request,
        CancellationToken cancellationToken = default) =>
        FromResult(await _contentService.UpdateGiftCardStatusAsync(id, request, cancellationToken));
}

/// <summary>
/// Admin operational <c>AppSettings</c> endpoints (<c>/api/admin/settings</c>) excluding SuperAdmin-only critical keys.
/// </summary>
[Route("api/admin/settings")]
[ApiExplorerSettings(GroupName = "Admin")]
[Authorize(Policy = "AdminOnly")]
public sealed class AdminSettingsController : BrasaApiControllerBase
{
    private readonly IAdminContentAndConfigApiService _contentService;

    /// <summary>
    /// Initializes a new <see cref="AdminSettingsController"/>.
    /// </summary>
    public AdminSettingsController(
        IAdminContentAndConfigApiService contentService,
        ILocalizationService localization)
        : base(localization)
    {
        _contentService = contentService;
    }

    /// <summary>Gets operational AppSettings editable by Admin staff (excluding SuperAdmin critical system keys).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<AdminAppSettingDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken = default) =>
        FromResult(await _contentService.GetNonCriticalSettingsAsync(cancellationToken));

    /// <summary>Updates non-critical operational AppSettings; returns 403 Forbidden if a SuperAdmin-only critical key is supplied.</summary>
    [HttpPut]
    [ProducesResponseType(typeof(IReadOnlyList<AdminAppSettingDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Update(
        [FromBody] UpdateAdminSettingsRequest request,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        FromResult(await _contentService.UpdateNonCriticalSettingsAsync(request, ResolveLanguage(lang), cancellationToken));
}
