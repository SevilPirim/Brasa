// File: Controllers/Api/Admin/AdminMenuController.cs
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Services.Common;
using Brasa.Services.DTOs;
using Brasa.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Brasa.Controllers.Api.Admin;

/// <summary>
/// Admin catalog CRUD endpoints for categories, reusable option groups, dishes, availability, soft delete/restore, and ordering.
/// </summary>
[Route("api/admin/menu")]
[ApiExplorerSettings(GroupName = "Admin")]
[Authorize(Policy = "AdminOnly")]
public sealed class AdminMenuController : BrasaApiControllerBase
{
    private readonly IAdminMenuApiService _menuService;

    /// <summary>
    /// Initializes a new <see cref="AdminMenuController"/>.
    /// </summary>
    public AdminMenuController(
        IAdminMenuApiService menuService,
        ILocalizationService localization)
        : base(localization)
    {
        _menuService = menuService;
    }

    /// <summary>Lists all menu categories in display order.</summary>
    [HttpGet("categories")]
    [ProducesResponseType(typeof(IReadOnlyList<AdminApiMenuCategoryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetCategories(CancellationToken cancellationToken = default) =>
        FromResult(await _menuService.GetCategoriesAsync(cancellationToken));

    /// <summary>Creates a new bilingual menu category.</summary>
    [HttpPost("categories")]
    [ProducesResponseType(typeof(AdminApiMenuCategoryDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateCategory(
        [FromBody] SaveMenuCategoryApiRequest request,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default)
    {
        Result<AdminApiMenuCategoryDto> result = await _menuService.CreateCategoryAsync(
            request,
            ResolveLanguage(lang),
            cancellationToken);

        return CreatedFromResult(result, dto => $"/api/admin/menu/categories/{dto.Id}");
    }

    /// <summary>Updates a menu category.</summary>
    [HttpPut("categories/{id:int}")]
    [ProducesResponseType(typeof(AdminApiMenuCategoryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateCategory(
        int id,
        [FromBody] SaveMenuCategoryApiRequest request,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        FromResult(await _menuService.UpdateCategoryAsync(id, request, ResolveLanguage(lang), cancellationToken));

    /// <summary>Toggles category public visibility.</summary>
    [HttpPost("categories/{id:int}/toggle")]
    [ProducesResponseType(typeof(AdminApiMenuCategoryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ToggleCategoryActive(
        int id,
        CancellationToken cancellationToken = default) =>
        FromResult(await _menuService.ToggleCategoryActiveAsync(id, cancellationToken));

    /// <summary>Reorders menu categories by ordered ID list or explicit SortOrder pairs.</summary>
    [HttpPut("categories/reorder")]
    [ProducesResponseType(typeof(IReadOnlyList<AdminApiMenuCategoryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ReorderCategories(
        [FromBody] ReorderIdsRequest request,
        CancellationToken cancellationToken = default) =>
        FromResult(await _menuService.ReorderCategoriesAsync(request, cancellationToken));

    /// <summary>Lists all reusable customization options (doneness, sides, add-ons).</summary>
    [HttpGet("options")]
    [ProducesResponseType(typeof(IReadOnlyList<AdminMenuOptionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetOptions(CancellationToken cancellationToken = default) =>
        FromResult(await _menuService.GetOptionsAsync(cancellationToken));

    /// <summary>Lists paginated dishes with optional category filter, search, and deleted visibility.</summary>
    [HttpGet("items")]
    [ProducesResponseType(typeof(PagedResult<AdminApiMenuItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetItems(
        [FromQuery] int? categoryId = null,
        [FromQuery] string? search = null,
        [FromQuery] bool includeDeleted = false,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        FromResult(await _menuService.GetItemsAsync(categoryId, search, includeDeleted, page, pageSize, cancellationToken));

    /// <summary>Creates a bilingual dual-currency dish and assigns customization option links.</summary>
    [HttpPost("items")]
    [ProducesResponseType(typeof(AdminApiMenuItemDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateItem(
        [FromBody] SaveMenuItemApiRequest request,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default)
    {
        Result<AdminApiMenuItemDto> result = await _menuService.CreateItemAsync(
            request,
            ResolveLanguage(lang),
            cancellationToken);

        return CreatedFromResult(result, dto => $"/api/admin/menu/items/{dto.Id}");
    }

    /// <summary>Updates a menu dish and synchronizes its option links.</summary>
    [HttpPut("items/{id:int}")]
    [ProducesResponseType(typeof(AdminApiMenuItemDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateItem(
        int id,
        [FromBody] SaveMenuItemApiRequest request,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        FromResult(await _menuService.UpdateItemAsync(id, request, ResolveLanguage(lang), cancellationToken));

    /// <summary>Toggles dish availability status.</summary>
    [HttpPost("items/{id:int}/toggle-availability")]
    [ProducesResponseType(typeof(AdminApiMenuItemDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ToggleAvailability(
        int id,
        CancellationToken cancellationToken = default) =>
        FromResult(await _menuService.ToggleItemAvailabilityAsync(id, cancellationToken));

    /// <summary>Soft-deletes an active menu dish.</summary>
    [HttpDelete("items/{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteItem(
        int id,
        CancellationToken cancellationToken = default) =>
        FromResult(await _menuService.SoftDeleteItemAsync(id, cancellationToken));

    /// <summary>Restores a previously soft-deleted dish.</summary>
    [HttpPost("items/{id:int}/restore")]
    [ProducesResponseType(typeof(AdminApiMenuItemDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RestoreItem(
        int id,
        CancellationToken cancellationToken = default) =>
        FromResult(await _menuService.RestoreItemAsync(id, cancellationToken));

    /// <summary>Updates dish SortOrder positions.</summary>
    [HttpPut("items/reorder")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ReorderItems(
        [FromBody] ReorderIdsRequest request,
        CancellationToken cancellationToken = default) =>
        FromResult(await _menuService.ReorderItemsAsync(request, cancellationToken));
}
