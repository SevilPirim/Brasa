// File: Domain/Entities/Reservation.cs
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Globalization;
using Brasa.Domain.Enums;

namespace Brasa.Domain.Entities;

/// <summary>
/// Table, terrace, or chef's counter reservation record.
/// </summary>
public class Reservation : BaseEntity
{
    /// <summary>Unique guest-facing booking code ("BR-" + 4 unambiguous characters).</summary>
    [Required(ErrorMessage = "Reservation code is required.")]
    [MaxLength(12, ErrorMessage = "Reservation code cannot exceed 12 characters.")]
    public string Code { get; set; } = string.Empty;

    /// <summary>Assigned table ID (nullable for 9+ guest private dining requests awaiting manual assignment).</summary>
    public int? TableId { get; set; }

    /// <summary>Calendar date of the reservation.</summary>
    [Column(TypeName = "date")]
    public DateOnly Date { get; set; }

    /// <summary>Reservation start time slot (e.g., 12:30..14:00 or 18:00..21:30).</summary>
    public TimeSpan TimeSlot { get; set; }

    /// <summary>Number of guests (1-12; 9+ flags private dining).</summary>
    [Range(1, 12, ErrorMessage = "Guest count must be between 1 and 12.")]
    public int Guests { get; set; }

    /// <summary>Requested dining area.</summary>
    public DiningArea Area { get; set; }

    /// <summary>True when party size is 9 or more and requires manual confirmation.</summary>
    public bool IsPrivateDining { get; set; }

    /// <summary>True when booking the 7-course chef's counter tasting menu.</summary>
    public bool IsCounterTasting { get; set; }

    /// <summary>Total chef's counter tasting price in USD ($85 per guest when applicable).</summary>
    [Range(typeof(decimal), "0.00", "50000.00", ErrorMessage = "USD tasting price cannot be negative.")]
    [Column(TypeName = "decimal(18,2)")]
    public decimal TastingPriceUsd { get; set; }

    /// <summary>Total chef's counter tasting price in AZN (145 ₼ per guest when applicable).</summary>
    [Range(typeof(decimal), "0.00", "100000.00", ErrorMessage = "AZN tasting price cannot be negative.")]
    [Column(TypeName = "decimal(18,2)")]
    public decimal TastingPriceAzn { get; set; }

    /// <summary>Primary guest full name.</summary>
    [Required(ErrorMessage = "Guest name is required.")]
    [MaxLength(120, ErrorMessage = "Guest name cannot exceed 120 characters.")]
    public string GuestName { get; set; } = string.Empty;

    /// <summary>Guest email address or contact number.</summary>
    [Required(ErrorMessage = "Guest contact is required.")]
    [MaxLength(160, ErrorMessage = "Guest contact cannot exceed 160 characters.")]
    public string Contact { get; set; } = string.Empty;

    /// <summary>Optional special occasion (birthday, anniversary, etc.).</summary>
    [MaxLength(120, ErrorMessage = "Occasion cannot exceed 120 characters.")]
    public string? Occasion { get; set; }

    /// <summary>Optional dietary or seating notes from the guest.</summary>
    [MaxLength(600, ErrorMessage = "Requests cannot exceed 600 characters.")]
    public string? Requests { get; set; }

    /// <summary>Current booking status.</summary>
    public ReservationStatus Status { get; set; } = ReservationStatus.Confirmed;

    /// <summary>Language active when the guest submitted the reservation.</summary>
    public Language Language { get; set; } = Language.En;

    /// <summary>Internal staff notes for host stand or private dining coordination.</summary>
    [MaxLength(400, ErrorMessage = "Staff notes cannot exceed 400 characters.")]
    public string? StaffNotes { get; set; }

    /// <summary>Optional registered customer user identifier when booked by an authenticated guest.</summary>
    public int? CustomerUserId { get; set; }

    /// <summary>UTC timestamp when the reservation was cancelled, if applicable.</summary>
    public DateTime? CancelledAtUtc { get; set; }

    /// <summary>Optional reason recorded when cancelling the reservation.</summary>
    [MaxLength(400, ErrorMessage = "Cancellation reason cannot exceed 400 characters.")]
    public string? CancelReason { get; set; }

    /// <summary>Optional user identifier of the customer or staff member who cancelled the reservation.</summary>
    public int? CancelledByUserId { get; set; }

    /// <summary>Assigned table navigation.</summary>
    public RestaurantTable? Table { get; set; }

    /// <summary>Optional registered customer navigation.</summary>
    public ApplicationUser? CustomerUser { get; set; }

    /// <summary>Optional user who performed cancellation navigation.</summary>
    public ApplicationUser? CancelledByUser { get; set; }

    /// <summary>Gets the tasting menu total price in the currency for the specified language.</summary>
    public decimal GetTastingPrice(Language language) => Money.Pick(TastingPriceUsd, TastingPriceAzn, language);

    /// <summary>Gets the formatted tasting menu total price.</summary>
    public string GetFormattedTastingPrice(Language language) => Money.Format(TastingPriceUsd, TastingPriceAzn, language);

    /// <summary>Gets the formatted 24-hour time slot string (HH:mm).</summary>
    [NotMapped]
    public string FormattedTimeSlot => TimeSlot.ToString(@"hh\:mm", CultureInfo.InvariantCulture);
}
