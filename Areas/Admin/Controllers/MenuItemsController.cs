// File: Areas/Admin/Controllers/MenuItemsController.cs
using System.Threading;
using System.Threading.Tasks;
using Brasa.Areas.Admin.Models;
using Brasa.Areas.Admin.Services;
using Brasa.Services.Common;
using Microsoft.AspNetCore.Mvc;

namespace Brasa.Areas.Admin.Controllers;

/// <summary>
/// Admin CRUD controller for managing dishes, bilingual descriptions, option links, availability, and soft delete.
/// </summary>
public sealed class MenuItemsController : AdminControllerBase
{
    private readonly IAdminMenuService _menuService;

    /// <summary>
    /// Initializes a new <see cref="MenuItemsController"/>.
    /// </summary>
    public MenuItemsController(IAdminMenuService menuService)
    {
        _menuService = menuService;
    }

    /// <summary>
    /// Lists menu items with category, search, and deleted-items filters.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Index(
        [FromQuery] int? categoryId = null,
        [FromQuery] string? search = null,
        [FromQuery] bool showDeleted = false,
        CancellationToken cancellationToken = default)
    {
        MenuItemListViewModel model = await _menuService.GetItemsAsync(categoryId, search, showDeleted, cancellationToken);
        return View(model);
    }

    /// <summary>
    /// Displays the create dish form.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken = default)
    {
        Result<MenuItemEditViewModel> result = await _menuService.GetItemForEditAsync(null, cancellationToken);
        return View("Edit", result.Value);
    }

    /// <summary>
    /// Creates a new dish with bilingual copy and linked customization options.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MenuItemEditViewModel model, CancellationToken cancellationToken = default)
    {
        model.Id = 0;
        if (!ModelState.IsValid)
        {
            await RepopulateMetadataAsync(model, cancellationToken);
            return View("Edit", model);
        }

        Result<int> saveResult = await _menuService.SaveItemAsync(model, cancellationToken);
        if (saveResult.IsFailure)
        {
            ApplyResultErrors(saveResult);
            await RepopulateMetadataAsync(model, cancellationToken);
            return View("Edit", model);
        }

        SetSuccessFlash(Pick($"«{model.NameAz}» təamı yaradıldı.", $"Dish '{model.NameEn}' created."));
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Displays the edit dish form.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken = default)
    {
        Result<MenuItemEditViewModel> result = await _menuService.GetItemForEditAsync(id, cancellationToken);
        if (result.IsFailure || result.Value is null)
        {
            SetErrorFlash(result.ErrorMessage ?? Pick("Menyu təamı tapılmadı.", "Menu item not found."));
            return RedirectToAction(nameof(Index));
        }

        return View(result.Value);
    }

    /// <summary>
    /// Updates an existing dish and its option links.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(MenuItemEditViewModel model, CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
        {
            await RepopulateMetadataAsync(model, cancellationToken);
            return View(model);
        }

        Result<int> saveResult = await _menuService.SaveItemAsync(model, cancellationToken);
        if (saveResult.IsFailure)
        {
            ApplyResultErrors(saveResult);
            await RepopulateMetadataAsync(model, cancellationToken);
            return View(model);
        }

        SetSuccessFlash(Pick($"«{model.NameAz}» təamı yeniləndi.", $"Dish '{model.NameEn}' updated."));
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Toggles availability of a dish without navigating away from the current filter.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleAvailability(
        int id,
        int? categoryId = null,
        string? search = null,
        bool showDeleted = false,
        CancellationToken cancellationToken = default)
    {
        Result<bool> result = await _menuService.ToggleItemAvailabilityAsync(id, cancellationToken);
        if (result.IsFailure)
        {
            SetErrorFlash(result.ErrorMessage ?? Pick("Mövcudluğu yeniləmək mümkün olmadı.", "Unable to update availability."));
        }
        else
        {
            SetSuccessFlash(result.Value
                ? Pick("Təam mövcud kimi qeyd edildi.", "Dish marked available.")
                : Pick("Təam bitmiş kimi qeyd edildi.", "Dish marked sold out / unavailable."));
        }

        return RedirectToAction(nameof(Index), new { categoryId, search, showDeleted });
    }

    /// <summary>
    /// Soft-deletes a dish from the active menu.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SoftDelete(
        int id,
        int? categoryId = null,
        string? search = null,
        CancellationToken cancellationToken = default)
    {
        Result result = await _menuService.SoftDeleteItemAsync(id, cancellationToken);
        if (result.IsFailure)
        {
            SetErrorFlash(result.ErrorMessage ?? Pick("Təamı silmək mümkün olmadı.", "Unable to delete dish."));
        }
        else
        {
            SetSuccessFlash(Pick("Təam silinmişlər arxivinə köçürüldü.", "Dish moved to deleted archive."));
        }

        return RedirectToAction(nameof(Index), new { categoryId, search });
    }

    /// <summary>
    /// Restores a previously soft-deleted dish.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Restore(
        int id,
        int? categoryId = null,
        string? search = null,
        CancellationToken cancellationToken = default)
    {
        Result result = await _menuService.RestoreItemAsync(id, cancellationToken);
        if (result.IsFailure)
        {
            SetErrorFlash(result.ErrorMessage ?? Pick("Təamı bərpa etmək mümkün olmadı.", "Unable to restore dish."));
        }
        else
        {
            SetSuccessFlash(Pick("Təam aktiv kataloqa bərpa olundu.", "Dish restored to active catalog."));
        }

        return RedirectToAction(nameof(Index), new { categoryId, search, showDeleted = true });
    }

    private async Task RepopulateMetadataAsync(MenuItemEditViewModel model, CancellationToken cancellationToken)
    {
        Result<MenuItemEditViewModel> fresh = await _menuService.GetItemForEditAsync(null, cancellationToken);
        if (fresh.Value is not null)
        {
            model.Categories = fresh.Value.Categories;
            if (model.Options.Count == 0)
            {
                model.Options = fresh.Value.Options;
            }
        }
    }
}
