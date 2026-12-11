// File: Services/Interfaces/IReservationService.cs
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Domain.Enums;
using Brasa.Services.Common;
using Brasa.Services.DTOs;

namespace Brasa.Services.Interfaces;

/// <summary>
/// Manages real-time floor-plan availability, bookings, cancellations, and ICS calendar exports.
/// </summary>
public interface IReservationService
{
    /// <summary>
    /// Returns active floor-plan tables with localized names, seating capacity, and 1000x700 SVG geometry.
    /// </summary>
    Task<Result<IReadOnlyList<TableLayoutDto>>> GetTablesAsync(
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Evaluates live table availability (<c>Free</c>, <c>Booked</c>, <c>TooSmall</c>, <c>TooBig</c>)
    /// and suggests the tightest-fit table for a given date, slot, and party size.
    /// </summary>
    Task<Result<ReservationAvailabilityResponseDto>> GetAvailabilityAsync(
        ReservationAvailabilityQuery query,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a table, terrace, counter tasting, or private-dining reservation inside a serializable/retried transaction.
    /// </summary>
    Task<Result<ReservationDto>> CreateAsync(
        CreateReservationRequest request,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a reservation optionally linked to a registered <paramref name="customerUserId"/>.
    /// </summary>
    Task<Result<ReservationDto>> CreateForCustomerAsync(
        int? customerUserId,
        CreateReservationRequest request,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves a reservation by its unique guest code ("BR-XXXX").
    /// </summary>
    Task<Result<ReservationDto>> GetByCodeAsync(
        string code,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Cancels an active reservation by booking code, freeing its table slot.
    /// </summary>
    Task<Result<ReservationDto>> CancelAsync(
        CancelReservationRequest request,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Builds an RFC 5545 <c>.ics</c> calendar attachment for an active reservation.
    /// </summary>
    Task<Result<(string FileName, string Content)>> BuildIcsAsync(
        string code,
        Language language,
        CancellationToken cancellationToken = default);
}
