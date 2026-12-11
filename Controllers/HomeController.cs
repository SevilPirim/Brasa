// File: Controllers/HomeController.cs
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Domain.Enums;
using Brasa.Services.Common;
using Brasa.Services.DTOs;
using Brasa.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Brasa.Controllers;

/// <summary>
/// Public MVC controller serving the single-page restaurant experience and language toggle.
/// </summary>
[ApiExplorerSettings(IgnoreApi = true)]
public sealed class HomeController : Controller
{
    private readonly ILocalizationService _localization;
    private readonly IRestaurantInfoService _infoService;

    /// <summary>
    /// Initializes a new <see cref="HomeController"/>.
    /// </summary>
    public HomeController(ILocalizationService localization, IRestaurantInfoService infoService)
    {
        _localization = localization;
        _infoService = infoService;
    }

    /// <summary>
    /// Serves the main BRASA single-page application shell.
    /// </summary>
    [HttpGet("/")]
    [HttpGet("/Home/Index")]
    public async Task<IActionResult> Index(
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default)
    {
        Language language = string.IsNullOrWhiteSpace(lang)
            ? _localization.GetCurrentLanguage()
            : _localization.ParseLanguage(lang);

        if (!string.IsNullOrWhiteSpace(lang))
        {
            _localization.SetLanguageCookie(language);
        }

        Result<RestaurantInfoDto> infoResult = await _infoService.GetInfoAsync(language, cancellationToken);
        ViewData["Language"] = _localization.ToCode(language);
        ViewData["BrandName"] = infoResult.Value?.BrandName ?? "BRASA";
        return View(infoResult.Value);
    }

    /// <summary>
    /// Persists the selected UI language cookie and redirects safely back to the caller URL.
    /// </summary>
    [HttpGet("/Home/SetLanguage")]
    public IActionResult SetLanguage([FromQuery] string lang = "en", [FromQuery] string? returnUrl = "/")
    {
        Language resolved = _localization.ParseLanguage(lang);
        _localization.SetLanguageCookie(resolved);

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Renders a friendly error page when an MVC route fails.
    /// </summary>
    [HttpGet("/Home/Error")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        ViewData["RequestId"] = Activity.Current?.Id ?? HttpContext.TraceIdentifier;
        return View();
    }
}
