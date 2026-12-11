// File: Areas/Admin/Controllers/MenuCategoriesController.cs
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Areas.Admin.Models;
using Brasa.Areas.Admin.Services;
using Brasa.Services.Common;
using Microsoft.AspNetCore.Mvc;

namespace Brasa.Areas.Admin.Controllers;

/// <summary>
/// Admin CRUD controller for managing <see cref="Domain.Entities.MenuCategory"/> records.
/// </summary>
public sealed class MenuCategoriesController : AdminControllerBase
{
    private readonly IAdminMenuService _menuService;

    /// <summary>
    /// Initializes a new <see cref="MenuCategoriesController"/>.
    /// </summary>
    public MenuCategoriesController(IAdminMenuService menuService)
    {
        _menuService = menuService;
    }

    /// <summary>
    /// Lists all menu categories.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<AdminMenuCategoryRow> categories = await _menuService.GetCategoriesAsync(cancellationToken);
        return View(categories);
    }

    /// <summary>
    /// Displays the create category form.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken = default)
    {
        Result<MenuCategoryEditViewModel> result = await _menuService.GetCategoryForEditAsync(null, cancellationToken);
        return View("Edit", result.Value);
    }

    /// <summary>
    /// Persists a newly created menu category.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MenuCategoryEditViewModel model, CancellationToken cancellationToken = default)
    {
        model.Id = 0;
        if (!ModelState.IsValid)
        {
            return View("Edit", model);
        }

        Result<int> saveResult = await _menuService.SaveCategoryAsync(model, cancellationToken);
        if (saveResult.IsFailure)
        {
            ApplyResultErrors(saveResult);
            return View("Edit", model);
        }

        SetSuccessFlash(Pick($"«{model.NameAz}» kateqoriyası yaradıldı.", $"Category '{model.NameEn}' created."));
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Displays the edit category form.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken = default)
    {
        Result<MenuCategoryEditViewModel> result = await _menuService.GetCategoryForEditAsync(id, cancellationToken);
        if (result.IsFailure || result.Value is null)
        {
            SetErrorFlash(result.ErrorMessage ?? Pick("Menyu kateqoriyası tapılmadı.", "Menu category not found."));
            return RedirectToAction(nameof(Index));
        }

        return View(result.Value);
    }

    /// <summary>
    /// Persists edits to an existing menu category.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(MenuCategoryEditViewModel model, CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        Result<int> saveResult = await _menuService.SaveCategoryAsync(model, cancellationToken);
        if (saveResult.IsFailure)
        {
            ApplyResultErrors(saveResult);
            return View(model);
        }

        SetSuccessFlash(Pick($"«{model.NameAz}» kateqoriyası yeniləndi.", $"Category '{model.NameEn}' updated."));
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Toggles public visibility of a category.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id, CancellationToken cancellationToken = default)
    {
        Result<bool> result = await _menuService.ToggleCategoryActiveAsync(id, cancellationToken);
        if (result.IsFailure)
        {
            SetErrorFlash(result.ErrorMessage ?? Pick("Kateqoriya statusunu dəyişmək mümkün olmadı.", "Unable to toggle category."));
        }
        else
        {
            SetSuccessFlash(result.Value
                ? Pick("Kateqoriya aktivləşdirildi.", "Category activated.")
                : Pick("Kateqoriya ictimai menyudan gizlədildi.", "Category hidden from public menu."));
        }

        return RedirectToAction(nameof(Index));
    }
}
