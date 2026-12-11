// File: Controllers/Api/ReservationsController.cs
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Infrastructure.Extensions;
using Brasa.Services.Common;
using Brasa.Services.DTOs;
using Brasa.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Brasa.Controllers.Api;

/// <summary>
/// Table, terrace, and chef's counter reservation endpoints.
/// </summary>
[Route("api/reservations")]
[ApiExplorerSettings(GroupName = "Public")]
public sealed class ReservationsController : BrasaApiControllerBase
{
    private readonly IReservationService _reservationService;

    /// <summary>
    /// Initializes a new <see cref="ReservationsController"/>.
    /// </summary>
    public ReservationsController(IReservationService reservationService, ILocalizationService localization)
        : base(localization)
    {
        _reservationService = reservationService;
    }

    /// <summary>
    /// Creates a new reservation and returns the generated booking code (<c>BR-XXXX</c>).
    /// </summary>
    [HttpPost]
    [EnableRateLimiting(WebApplicationBuilderExtensions.PublicPostRateLimitPolicy)]
    [ProducesResponseType(typeof(ReservationDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Create(
        [FromBody] CreateReservationRequest request,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default)
    {
        Result<ReservationDto> result = await _reservationService.CreateAsync(
            request,
            ResolveLanguage(lang),
            cancellationToken);

        return CreatedFromResult(result, dto => $"/api/reservations/{dto.Code}");
    }

    /// <summary>
    /// Retrieves an existing reservation by its unique booking code.
    /// </summary>
    [HttpGet("{code}")]
    [EnableRateLimiting(WebApplicationBuilderExtensions.PublicPostRateLimitPolicy)]
    [ProducesResponseType(typeof(ReservationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> GetByCode(
        string code,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        FromResult(await _reservationService.GetByCodeAsync(code, ResolveLanguage(lang), cancellationToken));

    /// <summary>
    /// Cancels an active reservation by code and releases the table slot.
    /// </summary>
    [HttpPost("cancel")]
    [EnableRateLimiting(WebApplicationBuilderExtensions.PublicPostRateLimitPolicy)]
    [ProducesResponseType(typeof(ReservationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Cancel(
        [FromBody] CancelReservationRequest request,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        FromResult(await _reservationService.CancelAsync(request, ResolveLanguage(lang), cancellationToken));

    /// <summary>
    /// Downloads an RFC 5545 <c>.ics</c> calendar invite for the reservation.
    /// </summary>
    [HttpGet("{code}/ics")]
    [EnableRateLimiting(WebApplicationBuilderExtensions.PublicPostRateLimitPolicy)]
    [Produces("text/calendar")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> DownloadIcs(
        string code,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default)
    {
        Result<(string FileName, string Content)> result =
            await _reservationService.BuildIcsAsync(code, ResolveLanguage(lang), cancellationToken);

        if (result.IsFailure)
        {
            return FromResult(result);
        }

        byte[] bytes = Encoding.UTF8.GetBytes(result.Value.Content);
        return File(bytes, "text/calendar; charset=utf-8", result.Value.FileName);
    }
}
