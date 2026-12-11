// File: Controllers/Api/SuperAdmin/SuperAdminSystemController.cs
using System.Threading;
using System.Threading.Tasks;
using Brasa.Services.DTOs;
using Brasa.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Brasa.Controllers.Api.SuperAdmin;

/// <summary>
/// SuperAdmin full system configuration (including critical operational keys &amp; read-only Swagger runtime flag),
/// maintenance jobs, and hard-delete endpoints (<c>/api/superadmin/system/**</c>).
/// </summary>
[Route("api/superadmin/system")]
[ApiExplorerSettings(GroupName = "SuperAdmin")]
[Authorize(Policy = "SuperAdminOnly")]
public sealed class SuperAdminSystemController : BrasaApiControllerBase
{
    private readonly ISuperAdminSystemService _systemService;

    /// <summary>
    /// Initializes a new <see cref="SuperAdminSystemController"/>.
    /// </summary>
    public SuperAdminSystemController(
        ISuperAdminSystemService systemService,
        ILocalizationService localization)
        : base(localization)
    {
        _systemService = systemService;
    }

    /// <summary>Gets all AppSettings (including critical keys such as CancelWindowHours and ModerateCustomerReplies) plus read-only Swagger:Enabled flag.</summary>
    [HttpGet("settings")]
    [ProducesResponseType(typeof(SuperAdminSystemSettingsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAllSettings(CancellationToken cancellationToken = default) =>
        FromResult(await _systemService.GetAllSettingsAsync(cancellationToken));

    /// <summary>Updates any operational or critical AppSetting key; rejects attempts to mutate the read-only Swagger:Enabled config flag.</summary>
    [HttpPut("settings")]
    [ProducesResponseType(typeof(SuperAdminSystemSettingsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> UpdateSettings(
        [FromBody] UpdateAdminSettingsRequest request,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        FromResult(await _systemService.UpdateSettingsAsync(request, ResolveLanguage(lang), cancellationToken));

    /// <summary>Recalculates rating averages and star distribution across all active approved guest reviews.</summary>
    [HttpPost("maintenance/recalculate-ratings")]
    [ProducesResponseType(typeof(RecalculateRatingsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> RecalculateRatings(CancellationToken cancellationToken = default) =>
        FromResult(await _systemService.RecalculateRatingsAsync(cancellationToken));

    /// <summary>Permanently purges soft-deleted reviews, replies, and menu items older than the requested retention days.</summary>
    [HttpPost("maintenance/purge-soft-deleted")]
    [ProducesResponseType(typeof(PurgeSoftDeletedResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> PurgeSoftDeleted(
        [FromQuery] int olderThanDays = 30,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        FromResult(await _systemService.PurgeSoftDeletedAsync(olderThanDays, ResolveLanguage(lang), cancellationToken));

    /// <summary>Marks all active digital gift cards whose expiration timestamp has elapsed as <c>Expired</c>.</summary>
    [HttpPost("maintenance/expire-gift-cards")]
    [ProducesResponseType(typeof(ExpireGiftCardsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ExpireGiftCards(CancellationToken cancellationToken = default) =>
        FromResult(await _systemService.ExpireGiftCardsAsync(cancellationToken));

    /// <summary>Permanently hard-deletes a review and its child replies bypassing soft-delete query filters.</summary>
    [HttpDelete("reviews/{id:int}")]
    [ProducesResponseType(typeof(HardDeleteResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> HardDeleteReview(
        int id,
        CancellationToken cancellationToken = default) =>
        FromResult(await _systemService.HardDeleteReviewAsync(id, cancellationToken));

    /// <summary>Permanently hard-deletes a menu item cleanly while preserving historical order line snapshots.</summary>
    [HttpDelete("menu-items/{id:int}")]
    [ProducesResponseType(typeof(HardDeleteResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> HardDeleteMenuItem(
        int id,
        CancellationToken cancellationToken = default) =>
        FromResult(await _systemService.HardDeleteMenuItemAsync(id, cancellationToken));
}
