// File: Areas/Admin/Controllers/CommunityAndConfigControllers.cs
using System;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Areas.Admin.Models;
using Brasa.Areas.Admin.Services;
using Brasa.Domain.Enums;
using Brasa.Services.Common;
using Microsoft.AspNetCore.Mvc;

namespace Brasa.Areas.Admin.Controllers;

/// <summary>
/// Admin controller for reading, toggling read status, replying via mailto, and deleting contact messages.
/// </summary>
public sealed class ContactMessagesController : AdminControllerBase
{
    private readonly IAdminCommunityAndConfigService _adminService;

    /// <summary>
    /// Initializes a new <see cref="ContactMessagesController"/>.
    /// </summary>
    public ContactMessagesController(IAdminCommunityAndConfigService adminService)
    {
        _adminService = adminService;
    }

    /// <summary>Displays paginated contact inbox messages.</summary>
    [HttpGet]
    public async Task<IActionResult> Index(
        [FromQuery] bool? unreadOnly = null,
        [FromQuery] string? search = null,
        [FromQuery] int page = 1,
        CancellationToken cancellationToken = default)
    {
        AdminContactInboxViewModel model = await _adminService.GetMessagesAsync(unreadOnly, search, page, 15, cancellationToken);
        return View(model);
    }

    /// <summary>Marks a message read or unread.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetRead(
        int id,
        bool isRead,
        bool? unreadOnly = null,
        string? search = null,
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        Result result = await _adminService.SetMessageReadAsync(id, isRead, ActorName, cancellationToken);
        if (result.IsFailure)
        {
            SetErrorFlash(result.ErrorMessage ?? Pick("Mesajı yeniləmək mümkün olmadı.", "Could not update message."));
        }
        else
        {
            SetSuccessFlash(isRead
                ? Pick("Mesaj oxunmuş kimi qeyd edildi.", "Message marked as read.")
                : Pick("Mesaj oxunmamış kimi qeyd edildi.", "Message marked as unread."));
        }

        return RedirectToAction(nameof(Index), new { unreadOnly, search, page });
    }

    /// <summary>Deletes a contact message.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(
        int id,
        bool? unreadOnly = null,
        string? search = null,
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        Result result = await _adminService.DeleteMessageAsync(id, ActorName, cancellationToken);
        if (result.IsFailure)
        {
            SetErrorFlash(result.ErrorMessage ?? Pick("Mesajı silmək mümkün olmadı.", "Could not delete message."));
        }
        else
        {
            SetSuccessFlash(Pick("Əlaqə mesajı silindi.", "Contact message deleted."));
        }

        return RedirectToAction(nameof(Index), new { unreadOnly, search, page });
    }
}

/// <summary>
/// Admin controller for managing newsletter subscribers and exporting CSV files.
/// </summary>
public sealed class NewsletterController : AdminControllerBase
{
    private readonly IAdminCommunityAndConfigService _adminService;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new <see cref="NewsletterController"/>.
    /// </summary>
    public NewsletterController(
        IAdminCommunityAndConfigService adminService,
        TimeProvider timeProvider)
    {
        _adminService = adminService;
        _timeProvider = timeProvider;
    }

    /// <summary>Displays paginated newsletter subscribers.</summary>
    [HttpGet]
    public async Task<IActionResult> Index(
        [FromQuery] string? search = null,
        [FromQuery] Language? language = null,
        [FromQuery] int page = 1,
        CancellationToken cancellationToken = default)
    {
        AdminNewsletterViewModel model = await _adminService.GetSubscribersAsync(search, language, page, 20, cancellationToken);
        return View(model);
    }

    /// <summary>Toggles complimentary first-visit dessert redemption status.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleDessertRedeemed(
        int id,
        string? search = null,
        Language? language = null,
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        Result<bool> result = await _adminService.ToggleDessertRedeemedAsync(id, ActorName, cancellationToken);
        if (result.IsFailure)
        {
            SetErrorFlash(result.ErrorMessage ?? Pick("Vauçer statusunu yeniləmək mümkün olmadı.", "Could not update voucher status."));
        }
        else
        {
            SetSuccessFlash(result.Value
                ? Pick("İlk ziyarət deserti istifadə edilmiş kimi qeyd edildi.", "First-visit dessert marked redeemed.")
                : Pick("İlk ziyarət deserti aktiv kimi qeyd edildi.", "First-visit dessert marked available."));
        }

        return RedirectToAction(nameof(Index), new { search, language, page });
    }

    /// <summary>Exports filtered subscribers as a CSV attachment.</summary>
    [HttpGet]
    public async Task<IActionResult> ExportCsv(
        [FromQuery] string? search = null,
        [FromQuery] Language? language = null,
        CancellationToken cancellationToken = default)
    {
        byte[] csvBytes = await _adminService.ExportSubscribersCsvAsync(search, language, cancellationToken);
        string dateStamp = _timeProvider.GetUtcNow().ToString("yyyyMMdd");
        return File(csvBytes, "text/csv; charset=utf-8", $"brasa-newsletter-{dateStamp}.csv");
    }
}

/// <summary>
/// Admin controller for inspecting issued digital gift cards and updating status.
/// </summary>
public sealed class GiftCardsController : AdminControllerBase
{
    private readonly IAdminCommunityAndConfigService _adminService;

    /// <summary>
    /// Initializes a new <see cref="GiftCardsController"/>.
    /// </summary>
    public GiftCardsController(IAdminCommunityAndConfigService adminService)
    {
        _adminService = adminService;
    }

    /// <summary>Displays paginated issued gift cards.</summary>
    [HttpGet]
    public async Task<IActionResult> Index(
        [FromQuery] GiftCardStatus? status = null,
        [FromQuery] string? search = null,
        [FromQuery] int page = 1,
        CancellationToken cancellationToken = default)
    {
        AdminGiftCardsViewModel model = await _adminService.GetGiftCardsAsync(status, search, page, 20, cancellationToken);
        return View(model);
    }

    /// <summary>Updates gift card lifecycle status.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(
        int id,
        GiftCardStatus targetStatus,
        GiftCardStatus? filterStatus = null,
        string? search = null,
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        Result result = await _adminService.UpdateGiftCardStatusAsync(id, targetStatus, ActorName, cancellationToken);
        if (result.IsFailure)
        {
            SetErrorFlash(result.ErrorMessage ?? Pick("Hədiyyə kartını yeniləmək mümkün olmadı.", "Could not update gift card."));
        }
        else
        {
            SetSuccessFlash(Pick($"Hədiyyə kartı statusu «{AdminL10n.T(targetStatus, true)}» olaraq yeniləndi.", $"Gift card status updated to {targetStatus}."));
        }

        return RedirectToAction(nameof(Index), new { status = filterStatus, search, page });
    }
}

/// <summary>
/// Admin controller for editing operational <see cref="Domain.Entities.AppSetting"/> rules and thresholds.
/// </summary>
public sealed class SettingsController : AdminControllerBase
{
    private readonly IAdminCommunityAndConfigService _adminService;

    /// <summary>
    /// Initializes a new <see cref="SettingsController"/>.
    /// </summary>
    public SettingsController(IAdminCommunityAndConfigService adminService)
    {
        _adminService = adminService;
    }

    /// <summary>Displays all configurable operational settings.</summary>
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken = default)
    {
        AdminAppSettingsViewModel model = await _adminService.GetSettingsAsync(cancellationToken);
        return View(model);
    }

    /// <summary>Validates and saves updated settings.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(AdminAppSettingsViewModel model, CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        Result result = await _adminService.SaveSettingsAsync(model, ActorName, cancellationToken);
        if (result.IsFailure)
        {
            ApplyResultErrors(result);
            return View(model);
        }

        SetSuccessFlash(Pick("Əməliyyat tənzimləmələri yeniləndi.", "Operational settings updated."));
        return RedirectToAction(nameof(Index));
    }
}

/// <summary>
/// Admin controller for editing bilingual venue contact info, hours, and map coordinates.
/// </summary>
public sealed class RestaurantInfoController : AdminControllerBase
{
    private readonly IAdminCommunityAndConfigService _adminService;

    /// <summary>
    /// Initializes a new <see cref="RestaurantInfoController"/>.
    /// </summary>
    public RestaurantInfoController(IAdminCommunityAndConfigService adminService)
    {
        _adminService = adminService;
    }

    /// <summary>Displays the RestaurantInfo editor.</summary>
    [HttpGet]
    public async Task<IActionResult> Edit(CancellationToken cancellationToken = default)
    {
        AdminRestaurantInfoEditViewModel model = await _adminService.GetRestaurantInfoAsync(cancellationToken);
        return View(model);
    }

    /// <summary>Persists updated RestaurantInfo values.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(AdminRestaurantInfoEditViewModel model, CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        Result result = await _adminService.SaveRestaurantInfoAsync(model, ActorName, cancellationToken);
        if (result.IsFailure)
        {
            ApplyResultErrors(result);
            return View(model);
        }

        SetSuccessFlash(Pick("Restoranın əlaqə məlumatları və iş saatları yadda saxlanıldı.", "Restaurant contact info and hours saved."));
        return RedirectToAction(nameof(Edit));
    }
}
