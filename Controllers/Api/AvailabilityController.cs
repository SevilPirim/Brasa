// File: Controllers/Api/AvailabilityController.cs
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Domain.Enums;
using Brasa.Services.Common;
using Brasa.Services.DTOs;
using Brasa.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Brasa.Controllers.Api;

/// <summary>
/// Real-time floor-plan geometry and table availability endpoints.
/// </summary>
[Route("api/availability")]
[ApiExplorerSettings(GroupName = "Public")]
public sealed class AvailabilityController : BrasaApiControllerBase
{
    private static readonly string[] TimeFormats = { @"hh\:mm", @"h\:mm", @"hh\:mm\:ss" };

    private readonly IReservationService _reservationService;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new <see cref="AvailabilityController"/>.
    /// </summary>
    public AvailabilityController(
        IReservationService reservationService,
        ILocalizationService localization,
        TimeProvider timeProvider)
        : base(localization)
    {
        _reservationService = reservationService;
        _timeProvider = timeProvider;
    }

    /// <summary>
    /// Returns active floor-plan table definitions with SVG coordinates for rendering the dining room layout.
    /// </summary>
    [HttpGet("/api/tables")]
    [ProducesResponseType(typeof(IReadOnlyList<TableLayoutDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTables(
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        FromResult(await _reservationService.GetTablesAsync(ResolveLanguage(lang), cancellationToken));

    /// <summary>
    /// Evaluates availability across all tables for a date, time slot (<c>HH:mm</c>), and party size.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ReservationAvailabilityResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetAvailability(
        [FromQuery] DateOnly? date = null,
        [FromQuery] string? time = "19:00",
        [FromQuery] int guests = 2,
        [FromQuery] DiningArea? area = null,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default)
    {
        Language language = ResolveLanguage(lang);
        DateOnly effectiveDate = date ?? DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);

        TimeSpan parsedTime;
        if (string.IsNullOrWhiteSpace(time))
        {
            parsedTime = new TimeSpan(19, 0, 0);
        }
        else if (!TimeSpan.TryParseExact(time.Trim(), TimeFormats, CultureInfo.InvariantCulture, out parsedTime))
        {
            return FromResult(Result<ReservationAvailabilityResponseDto>.ValidationFailure(
                "time",
                Localization.Pick(
                    "Invalid time format. Use HH:mm (e.g., 19:00).",
                    "Saat formatı yanlışdır. HH:mm formatından istifadə edin (məs: 19:00).",
                    language)));
        }

        var query = new ReservationAvailabilityQuery
        {
            Date = effectiveDate,
            TimeSlot = parsedTime,
            Guests = guests,
            Area = area
        };

        return FromResult(await _reservationService.GetAvailabilityAsync(query, language, cancellationToken));
    }
}
