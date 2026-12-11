// File: Areas/Admin/Controllers/ReviewsController.cs
using System.Threading;
using System.Threading.Tasks;
using Brasa.Areas.Admin.Models;
using Brasa.Areas.Admin.Services;
using Brasa.Domain.Enums;
using Brasa.Services.Common;
using Microsoft.AspNetCore.Mvc;

namespace Brasa.Areas.Admin.Controllers;

/// <summary>
/// Admin controller for review moderation, bulk actions, featured pinning, and soft deletion.
/// </summary>
public sealed class ReviewsController : AdminControllerBase
{
    private readonly IAdminCommunityAndConfigService _adminService;

    /// <summary>
    /// Initializes a new <see cref="ReviewsController"/>.
    /// </summary>
    public ReviewsController(IAdminCommunityAndConfigService adminService)
    {
        _adminService = adminService;
    }

    /// <summary>
    /// Displays the review moderation table and approved rating summary.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Index(
        [FromQuery] ReviewStatus? status = null,
        [FromQuery] string? search = null,
        [FromQuery] bool showDeleted = false,
        [FromQuery] int page = 1,
        CancellationToken cancellationToken = default)
    {
        AdminReviewsViewModel model = await _adminService.GetReviewsAsync(status, search, showDeleted, page, 15, cancellationToken);
        return View(model);
    }

    /// <summary>Approves or rejects a single review.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Moderate(
        int id,
        ReviewStatus targetStatus,
        string? moderationNote = null,
        ReviewStatus? filterStatus = null,
        string? search = null,
        bool showDeleted = false,
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        Result result = await _adminService.ModerateReviewAsync(id, targetStatus, moderationNote, ActorName, cancellationToken);
        if (result.IsFailure)
        {
            SetErrorFlash(result.ErrorMessage ?? Pick("Moderasiya uğursuz oldu.", "Moderation failed."));
        }
        else
        {
            SetSuccessFlash(Pick($"Rəy «{AdminL10n.T(targetStatus, true)}» kimi qeyd edildi.", $"Review marked {targetStatus}."));
        }

        return RedirectToAction(nameof(Index), new { status = filterStatus, search, showDeleted, page });
    }

    /// <summary>Toggles featured pin state on a review.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleFeatured(
        int id,
        ReviewStatus? filterStatus = null,
        string? search = null,
        bool showDeleted = false,
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        Result<bool> result = await _adminService.ToggleReviewFeaturedAsync(id, ActorName, cancellationToken);
        if (result.IsFailure)
        {
            SetErrorFlash(result.ErrorMessage ?? Pick("Seçilmiş statusunu yeniləmək mümkün olmadı.", "Could not update featured state."));
        }
        else
        {
            SetSuccessFlash(result.Value
                ? Pick("Rəy seçilmiş kimi bərkidildi.", "Review pinned as featured.")
                : Pick("Rəyin bərkidilməsi çıxarıldı.", "Review unpinned."));
        }

        return RedirectToAction(nameof(Index), new { status = filterStatus, search, showDeleted, page });
    }

    /// <summary>Soft-deletes a review.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SoftDelete(
        int id,
        ReviewStatus? filterStatus = null,
        string? search = null,
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        Result result = await _adminService.SetReviewDeletedAsync(id, true, ActorName, cancellationToken);
        if (result.IsFailure)
        {
            SetErrorFlash(result.ErrorMessage ?? Pick("Rəyi silmək mümkün olmadı.", "Could not delete review."));
        }
        else
        {
            SetSuccessFlash(Pick("Rəy silinmişlər arxivinə köçürüldü.", "Review moved to deleted archive."));
        }

        return RedirectToAction(nameof(Index), new { status = filterStatus, search, page });
    }

    /// <summary>Restores a soft-deleted review.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Restore(
        int id,
        ReviewStatus? filterStatus = null,
        string? search = null,
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        Result result = await _adminService.SetReviewDeletedAsync(id, false, ActorName, cancellationToken);
        if (result.IsFailure)
        {
            SetErrorFlash(result.ErrorMessage ?? Pick("Rəyi bərpa etmək mümkün olmadı.", "Could not restore review."));
        }
        else
        {
            SetSuccessFlash(Pick("Rəy bərpa edildi.", "Review restored."));
        }

        return RedirectToAction(nameof(Index), new { status = filterStatus, search, showDeleted = true, page });
    }

    /// <summary>Applies bulk Approve, Reject, or Delete across selected reviews.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BulkAction(
        int[] selectedIds,
        string bulkAction,
        ReviewStatus? filterStatus = null,
        string? search = null,
        bool showDeleted = false,
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        Result<int> result = await _adminService.BulkModerateReviewsAsync(selectedIds, bulkAction, ActorName, cancellationToken);
        if (result.IsFailure)
        {
            SetErrorFlash(result.ErrorMessage ?? Pick("Toplu əməliyyat uğursuz oldu.", "Bulk action failed."));
        }
        else
        {
            SetSuccessFlash(Pick(
                $"{result.Value} rəy üçün «{AdminL10n.BulkActionLabel(bulkAction, true)}» tətbiq edildi.",
                $"Applied '{bulkAction}' to {result.Value} review(s)."));
        }

        return RedirectToAction(nameof(Index), new { status = filterStatus, search, showDeleted, page });
    }
}
