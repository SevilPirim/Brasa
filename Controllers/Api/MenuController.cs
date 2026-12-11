// File: Controllers/Api/MenuController.cs
using System.Threading;
using System.Threading.Tasks;
using Brasa.Services.DTOs;
using Brasa.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Brasa.Controllers.Api;

/// <summary>
/// Public menu catalog endpoints supporting category filtering, dietary flags, and item customization details.
/// </summary>
[Route("api/menu")]
[ApiExplorerSettings(GroupName = "Public")]
public sealed class MenuController : BrasaApiControllerBase
{
    private readonly IMenuService _menuService;

    /// <summary>
    /// Initializes a new <see cref="MenuController"/>.
    /// </summary>
    public MenuController(IMenuService menuService, ILocalizationService localization)
        : base(localization)
    {
        _menuService = menuService;
    }

    /// <summary>
    /// Lists active menu categories and dishes filtered by category slug, dietary flags, and search term.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(MenuResponseDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMenu(
        [FromQuery] string? category = null,
        [FromQuery] bool veg = false,
        [FromQuery] bool spicy = false,
        [FromQuery] bool gf = false,
        [FromQuery] string? search = null,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default)
    {
        var filter = new MenuFilterRequest
        {
            CategorySlug = category,
            Vegetarian = veg,
            Spicy = spicy,
            GlutenFree = gf,
            Search = search
        };

        return FromResult(await _menuService.GetMenuAsync(filter, ResolveLanguage(lang), cancellationToken));
    }

    /// <summary>
    /// Returns full dish details and available customization options by dish ID.
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(MenuItemDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetItemById(
        int id,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        FromResult(await _menuService.GetItemDetailsAsync(id, ResolveLanguage(lang), cancellationToken));

    /// <summary>
    /// Returns full dish details and available customization options by dish slug.
    /// </summary>
    [HttpGet("slug/{slug}")]
    [ProducesResponseType(typeof(MenuItemDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetItemBySlug(
        string slug,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        FromResult(await _menuService.GetItemDetailsBySlugAsync(slug, ResolveLanguage(lang), cancellationToken));
}
