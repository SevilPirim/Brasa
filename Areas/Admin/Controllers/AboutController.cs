// File: Areas/Admin/Controllers/AboutController.cs
using System.Threading;
using System.Threading.Tasks;
using Brasa.Areas.Admin.Models;
using Brasa.Areas.Admin.Services;
using Brasa.Services.Common;
using Microsoft.AspNetCore.Mvc;

namespace Brasa.Areas.Admin.Controllers;

/// <summary>
/// Admin CMS controller for editing the bilingual About section, chef highlight, and statistics.
/// </summary>
public sealed class AboutController : AdminControllerBase
{
    private readonly IAdminAboutService _aboutService;

    /// <summary>
    /// Initializes a new <see cref="AboutController"/>.
    /// </summary>
    public AboutController(IAdminAboutService aboutService)
    {
        _aboutService = aboutService;
    }

    /// <summary>
    /// Displays the About CMS editor.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Edit(CancellationToken cancellationToken = default)
    {
        Result<AboutSectionEditViewModel> result = await _aboutService.GetAboutForEditAsync(cancellationToken);
        return View(result.Value);
    }

    /// <summary>
    /// Saves updated About CMS copy, imagery URLs, and ordered statistic cards.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(AboutSectionEditViewModel model, CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        Result result = await _aboutService.SaveAboutAsync(model, cancellationToken);
        if (result.IsFailure)
        {
            ApplyResultErrors(result);
            return View(model);
        }

        SetSuccessFlash(Pick("Haqqımızda bölməsi və göstəricilər yadda saxlanıldı.", "About CMS content and statistics saved."));
        return RedirectToAction(nameof(Edit));
    }
}
