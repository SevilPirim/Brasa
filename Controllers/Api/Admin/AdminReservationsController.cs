// File: Controllers/Api/Admin/AdminReservationsController.cs
using System.Threading;
using System.Threading.Tasks;
using Brasa.Services.Common;
using Brasa.Services.DTOs;
using Brasa.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Brasa.Controllers.Api.Admin;

/// <summary>
/// Admin reservation desk API for filtering, table reassignment, status transitions, cancellation, and staff booking creation.
/// </summary>
[Route("api/admin/reservations")]
[ApiExplorerSettings(GroupName = "Admin")]
[Authorize(Policy = "AdminOnly")]
public sealed class AdminReservationsController : BrasaApiControllerBase
{
    private readonly IAdminReservationsApiService _reservationsService;

    /// <summary>
    /// Initializes a new <see cref="AdminReservationsController"/>.
    /// </summary>
    public AdminReservationsController(
        IAdminReservationsApiService reservationsService,
        ILocalizationService localization)
        : base(localization)
    {
        _reservationsService = reservationsService;
    }

    /// <summary>Lists reservations with optional filters for date range, status, dining area, code, guest, private dining, sorting, and paging.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<AdminApiReservationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> List(
        [FromQuery] AdminReservationFilterQuery query,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        FromResult(await _reservationsService.ListAsync(query, ResolveLanguage(lang), cancellationToken));

    /// <summary>Gets full details of a reservation by numeric ID.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(AdminApiReservationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        int id,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        FromResult(await _reservationsService.GetByIdAsync(id, ResolveLanguage(lang), cancellationToken));

    /// <summary>Updates reservation status (Confirmed, Completed, NoShow, Cancelled) with conflict checks and audit logging.</summary>
    [HttpPut("{id:int}/status")]
    [ProducesResponseType(typeof(AdminApiReservationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateStatus(
        int id,
        [FromBody] UpdateAdminReservationStatusRequest request,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        FromResult(await _reservationsService.UpdateStatusAsync(id, request, ResolveLanguage(lang), cancellationToken));

    /// <summary>Reassigns the floor-plan table on a reservation inside a conflict-checked database transaction.</summary>
    [HttpPut("{id:int}/table")]
    [ProducesResponseType(typeof(AdminApiReservationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ReassignTable(
        int id,
        [FromBody] ReassignReservationTableRequest request,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        FromResult(await _reservationsService.ReassignTableAsync(id, request, ResolveLanguage(lang), cancellationToken));

    /// <summary>Cancels any reservation immediately on behalf of staff with optional reason.</summary>
    [HttpPost("{id:int}/cancel")]
    [ProducesResponseType(typeof(AdminApiReservationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Cancel(
        int id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] AdminCancelReasonRequest? request = null,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        FromResult(await _reservationsService.CancelAsync(
            id,
            request ?? new AdminCancelReasonRequest(),
            ResolveLanguage(lang),
            cancellationToken));

    /// <summary>Creates a reservation for a guest using core slot, capacity, private dining, and counter tasting rules.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(AdminApiReservationDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(
        [FromBody] AdminCreateReservationRequest request,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default)
    {
        Result<AdminApiReservationDto> result = await _reservationsService.CreateAsync(
            request,
            ResolveLanguage(lang),
            cancellationToken);

        return CreatedFromResult(result, dto => $"/api/admin/reservations/{dto.Id}");
    }
}
