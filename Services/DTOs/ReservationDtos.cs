// File: Services/DTOs/ReservationDtos.cs
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Brasa.Domain.Enums;

namespace Brasa.Services.DTOs;

/// <summary>
/// Availability status of a physical table for a requested date, time slot, and party size.
/// </summary>
public enum TableAvailabilityStatus
{
    /// <summary>Table fits the party size and is open for booking.</summary>
    Free = 0,

    /// <summary>Table already has a non-cancelled reservation for that slot.</summary>
    Booked = 1,

    /// <summary>Table seat capacity is smaller than the requested party size.</summary>
    TooSmall = 2,

    /// <summary>Table is disproportionately oversized for the requested party size.</summary>
    TooBig = 3,

    /// <summary>Table is temporarily disabled by staff.</summary>
    Inactive = 4
}

/// <summary>
/// Request parameters for checking table availability across the floor plan.
/// </summary>
public sealed record ReservationAvailabilityQuery
{
    /// <summary>Target reservation calendar date.</summary>
    [Required(ErrorMessage = "Reservation date is required.")]
    public DateOnly Date { get; init; }

    /// <summary>Target reservation slot start time (HH:mm).</summary>
    [Required(ErrorMessage = "Time slot is required.")]
    public TimeSpan TimeSlot { get; init; }

    /// <summary>Party guest count (1 to 12).</summary>
    [Range(1, 12, ErrorMessage = "Guest count must be between 1 and 12.")]
    public int Guests { get; init; }

    /// <summary>Optional dining area filter.</summary>
    public DiningArea? Area { get; init; }
}

/// <summary>
/// Static physical table layout metadata projected for the 1000x700 SVG floor plan.
/// </summary>
public sealed record TableLayoutDto(
    int TableId,
    string Code,
    string Name,
    string NameEn,
    string NameAz,
    DiningArea Area,
    int Capacity,
    int FloorPlanX,
    int FloorPlanY,
    int FloorPlanWidth,
    int FloorPlanHeight,
    string Shape,
    int SortOrder);

/// <summary>
/// Per-table availability and SVG floor-plan metadata.
/// </summary>
public sealed record TableAvailabilityDto(
    int TableId,
    string Code,
    string Name,
    DiningArea Area,
    int Capacity,
    int FloorPlanX,
    int FloorPlanY,
    int FloorPlanWidth,
    int FloorPlanHeight,
    string Shape,
    TableAvailabilityStatus AvailabilityStatus,
    bool IsSelectable);

/// <summary>
/// Complete availability grid response for a date, slot, and guest count.
/// </summary>
public sealed record ReservationAvailabilityResponseDto(
    DateOnly Date,
    TimeSpan TimeSlot,
    string FormattedTimeSlot,
    int Guests,
    bool IsPrivateDining,
    decimal CounterPricePerGuest,
    string FormattedCounterPricePerGuest,
    decimal CounterTotalPrice,
    string FormattedCounterTotalPrice,
    IReadOnlyList<string> AvailableTimeSlots,
    int? SuggestedTableId,
    string? SuggestedTableCode,
    IReadOnlyList<TableAvailabilityDto> Tables);

/// <summary>
/// Public request payload to create a table or chef's counter reservation.
/// </summary>
public sealed record CreateReservationRequest
{
    /// <summary>Reservation calendar date.</summary>
    [Required(ErrorMessage = "Date is required.")]
    public DateOnly Date { get; init; }

    /// <summary>Reservation start time slot.</summary>
    [Required(ErrorMessage = "Time slot is required.")]
    public TimeSpan TimeSlot { get; init; }

    /// <summary>Party size between 1 and 12 guests.</summary>
    [Range(1, 12, ErrorMessage = "Guest count must be between 1 and 12.")]
    public int Guests { get; init; }

    /// <summary>Requested dining area (Counter, MainHall, or Terrace).</summary>
    public DiningArea Area { get; init; }

    /// <summary>Optional explicitly chosen table ID; when omitted, best-fit table is suggested.</summary>
    public int? TableId { get; init; }

    /// <summary>Set true when booking the 7-course chef's counter tasting menu.</summary>
    public bool IsCounterTasting { get; init; }

    /// <summary>Primary guest full name.</summary>
    [Required(ErrorMessage = "Guest name is required.")]
    [MaxLength(120, ErrorMessage = "Guest name cannot exceed 120 characters.")]
    public string GuestName { get; init; } = string.Empty;

    /// <summary>Guest email address or phone number.</summary>
    [Required(ErrorMessage = "Contact phone or email is required.")]
    [MaxLength(160, ErrorMessage = "Contact cannot exceed 160 characters.")]
    public string Contact { get; init; } = string.Empty;

    /// <summary>Optional special occasion note.</summary>
    [MaxLength(120, ErrorMessage = "Occasion cannot exceed 120 characters.")]
    public string? Occasion { get; init; }

    /// <summary>Optional dietary or seating preferences.</summary>
    [MaxLength(600, ErrorMessage = "Requests cannot exceed 600 characters.")]
    public string? Requests { get; init; }
}

/// <summary>
/// Request payload to cancel an existing reservation by its booking code.
/// </summary>
public sealed record CancelReservationRequest
{
    /// <summary>Unique reservation code ("BR-XXXX").</summary>
    [Required(ErrorMessage = "Reservation code is required.")]
    [MaxLength(12, ErrorMessage = "Reservation code cannot exceed 12 characters.")]
    public string Code { get; init; } = string.Empty;

    /// <summary>Contact email or phone verification string matching the reservation.</summary>
    [Required(ErrorMessage = "Contact verification (email or phone) is required.")]
    [MaxLength(160, ErrorMessage = "Contact cannot exceed 160 characters.")]
    public string Contact { get; init; } = string.Empty;
}

/// <summary>
/// Reservation confirmation and lookup details.
/// </summary>
public sealed record ReservationDto(
    int Id,
    string Code,
    DateOnly Date,
    TimeSpan TimeSlot,
    string FormattedTimeSlot,
    int Guests,
    DiningArea Area,
    int? TableId,
    string? TableCode,
    string? TableName,
    bool IsPrivateDining,
    bool IsCounterTasting,
    decimal TastingPrice,
    string FormattedTastingPrice,
    decimal TastingPriceUsd,
    decimal TastingPriceAzn,
    string GuestName,
    string Contact,
    string? Occasion,
    string? Requests,
    ReservationStatus Status,
    Language Language,
    DateTime CreatedAtUtc,
    string Notice);
