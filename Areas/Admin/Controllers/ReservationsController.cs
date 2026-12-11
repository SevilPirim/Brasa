// File: Areas/Admin/Controllers/ReservationsController.cs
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
/// Admin controller for the reservation day grid, status management, and conflict-safe table reassignment.
/// </summary>
public sealed class ReservationsController : AdminControllerBase
{
    private readonly IAdminReservationService _reservationService;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new <see cref="ReservationsController"/>.
    /// </summary>
    public ReservationsController(
        IAdminReservationService reservationService,
        TimeProvider timeProvider)
    {
        _reservationService = reservationService;
        _timeProvider = timeProvider;
    }

    /// <summary>
    /// Displays the interactive day grid and paginated reservations list.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Index(
        [FromQuery] DateOnly? date = null,
        [FromQuery] DiningArea? area = null,
        [FromQuery] ReservationStatus? status = null,
        [FromQuery] string? search = null,
        [FromQuery] int page = 1,
        CancellationToken cancellationToken = default)
    {
        DateOnly effectiveDate = date ?? DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);
        AdminReservationsViewModel model = await _reservationService.GetReservationsAsync(
            effectiveDate, area, status, search, page, 15, cancellationToken);
        return View(model);
    }

    /// <summary>
    /// Updates reservation status (Confirmed, Seated, Completed, Cancelled, NoShow).
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(
        int id,
        ReservationStatus status,
        DateOnly date,
        DiningArea? area = null,
        ReservationStatus? filterStatus = null,
        string? search = null,
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        Result result = await _reservationService.UpdateStatusAsync(id, status, ActorName, cancellationToken);
        if (result.IsFailure)
        {
            SetErrorFlash(result.ErrorMessage ?? Pick("Rezervasiya statusunu yeniləmək mümkün olmadı.", "Could not update reservation status."));
        }
        else
        {
            SetSuccessFlash(Pick(
                $"Rezervasiya statusu «{AdminL10n.T(status, true)}» olaraq yeniləndi.",
                $"Reservation status updated to {status}."));
        }

        return RedirectToAction(nameof(Index), new { date = date.ToString("yyyy-MM-dd"), area, status = filterStatus, search, page });
    }

    /// <summary>
    /// Reassigns a reservation to a new table with slot conflict and capacity checks.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReassignTable(
        int id,
        int? tableId,
        string? staffNotes,
        DateOnly date,
        DiningArea? area = null,
        ReservationStatus? filterStatus = null,
        string? search = null,
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        Result result = await _reservationService.ReassignTableAsync(id, tableId, staffNotes, ActorName, cancellationToken);
        if (result.IsFailure)
        {
            SetErrorFlash(result.ErrorMessage ?? Pick("Masa təyinatını dəyişmək mümkün olmadı.", "Could not reassign table."));
        }
        else
        {
            SetSuccessFlash(Pick("Masa təyinatı və qeydlər yadda saxlanıldı.", "Table assignment and notes saved."));
        }

        return RedirectToAction(nameof(Index), new { date = date.ToString("yyyy-MM-dd"), area, status = filterStatus, search, page });
    }
}
