// File: Services/Validators/ReservationValidators.cs
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Domain.Entities;
using Brasa.Domain.Enums;
using Brasa.Services.Common;
using Brasa.Services.DTOs;

namespace Brasa.Services.Validators;

/// <summary>
/// Shared time-slot rules and slot enumeration for BRASA lunch and dinner services.
/// </summary>
public static class ReservationSlotRules
{
    /// <summary>Lunch service window: 12:30 to 14:00.</summary>
    public static readonly TimeSpan LunchStart = new(12, 30, 0);

    /// <summary>Lunch service final seating slot: 14:00.</summary>
    public static readonly TimeSpan LunchEnd = new(14, 0, 0);

    /// <summary>Dinner service window: 18:00 to 21:30.</summary>
    public static readonly TimeSpan DinnerStart = new(18, 0, 0);

    /// <summary>Dinner service final seating slot: 21:30.</summary>
    public static readonly TimeSpan DinnerEnd = new(21, 30, 0);

    /// <summary>
    /// Generates all valid reservation time slots using the configured minute interval.
    /// </summary>
    public static IReadOnlyList<TimeSpan> GetValidSlots(int stepMinutes = 30)
    {
        int safeStep = stepMinutes is > 0 and <= 60 ? stepMinutes : 30;
        var slots = new List<TimeSpan>();

        for (TimeSpan t = LunchStart; t <= LunchEnd; t = t.Add(TimeSpan.FromMinutes(safeStep)))
        {
            slots.Add(t);
        }

        for (TimeSpan t = DinnerStart; t <= DinnerEnd; t = t.Add(TimeSpan.FromMinutes(safeStep)))
        {
            slots.Add(t);
        }

        return slots;
    }

    /// <summary>
    /// Checks whether <paramref name="slot"/> matches a valid lunch or dinner reservation slot.
    /// </summary>
    public static bool IsValidSlot(TimeSpan slot, int stepMinutes = 30) =>
        GetValidSlots(stepMinutes).Contains(slot);
}

/// <summary>
/// Validates <see cref="CreateReservationRequest"/> against booking horizon, time-slot, party-size, and contact rules.
/// </summary>
public sealed class CreateReservationRequestValidator : IRequestValidator<CreateReservationRequest>
{
    private readonly AppSettingsReader _settingsReader;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new <see cref="CreateReservationRequestValidator"/>.
    /// </summary>
    public CreateReservationRequestValidator(AppSettingsReader settingsReader, TimeProvider timeProvider)
    {
        _settingsReader = settingsReader;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task<ValidationSummary> ValidateAsync(
        CreateReservationRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        var summary = new ValidationSummary();
        BrasaOperationalSettings settings = await _settingsReader.GetAsync(cancellationToken);

        DateTimeOffset nowLocal = _timeProvider.GetLocalNow();
        DateOnly today = DateOnly.FromDateTime(nowLocal.DateTime);
        DateOnly maxDate = today.AddDays(settings.BookingDaysAhead);

        if (request.Date < today)
        {
            summary.AddError(nameof(request.Date), LocalizedText.Pick(
                "Reservation date cannot be in the past.",
                "Rezervasiya tarixi keçmişdə ola bilməz.",
                language));
        }
        else if (request.Date > maxDate)
        {
            summary.AddError(nameof(request.Date), LocalizedText.Pick(
                $"Reservations can be made up to {settings.BookingDaysAhead} days in advance.",
                $"Rezervasiya ən çox {settings.BookingDaysAhead} gün öncədən edilə bilər.",
                language));
        }

        if (!ReservationSlotRules.IsValidSlot(request.TimeSlot, settings.SlotStepMinutes))
        {
            summary.AddError(nameof(request.TimeSlot), LocalizedText.Pick(
                "Please choose a valid lunch (12:30-14:00) or dinner (18:00-21:30) time slot.",
                "Zəhmət olmasa nahar (12:30-14:00) və ya şam (18:00-21:30) üçün uyğun saat seçin.",
                language));
        }
        else if (request.Date == today && request.TimeSlot <= nowLocal.TimeOfDay)
        {
            summary.AddError(nameof(request.TimeSlot), LocalizedText.Pick(
                "Selected time slot has already passed for today.",
                "Seçdiyiniz saat bu gün üçün artıq keçmişdir.",
                language));
        }

        if (request.Guests is < 1 or > 12)
        {
            summary.AddError(nameof(request.Guests), LocalizedText.Pick(
                "Party size must be between 1 and 12 guests.",
                "Qonaq sayı 1 ilə 12 arasında olmalıdır.",
                language));
        }

        if (request.Area == DiningArea.Counter && request.Guests >= settings.PrivateDiningMinGuests)
        {
            summary.AddError(nameof(request.Area), LocalizedText.Pick(
                "Private dining (9+ guests) is hosted in the Main Hall rather than the Chef's Counter.",
                "9+ qonaq üçün fərdi tədbirlər aşpaz tezgahında deyil, əsas zalda təşkil olunur.",
                language));
        }

        if (string.IsNullOrWhiteSpace(request.GuestName) || request.GuestName.Trim().Length < 2)
        {
            summary.AddError(nameof(request.GuestName), LocalizedText.Pick(
                "Please enter a valid guest name (at least 2 characters).",
                "Zəhmət olmasa düzgün qonaq adı daxil edin (ən azı 2 simvol).",
                language));
        }

        if (string.IsNullOrWhiteSpace(request.Contact) || request.Contact.Trim().Length < 5)
        {
            summary.AddError(nameof(request.Contact), LocalizedText.Pick(
                "Please enter a valid email address or phone number.",
                "Zəhmət olmasa düzgün e-poçt və ya telefon nömrəsi daxil edin.",
                language));
        }

        if (request.TableId is <= 0)
        {
            summary.AddError(nameof(request.TableId), LocalizedText.Pick(
                "Selected table identifier is invalid.",
                "Seçilmiş masa identifikatoru düzgün deyil.",
                language));
        }

        return summary;
    }
}

/// <summary>
/// Validates <see cref="CancelReservationRequest"/>.
/// </summary>
public sealed class CancelReservationRequestValidator : IRequestValidator<CancelReservationRequest>
{
    /// <inheritdoc />
    public Task<ValidationSummary> ValidateAsync(
        CancelReservationRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        var summary = new ValidationSummary();

        if (string.IsNullOrWhiteSpace(request.Code) || !request.Code.Trim().StartsWith("BR-", StringComparison.OrdinalIgnoreCase))
        {
            summary.AddError(nameof(request.Code), LocalizedText.Pick(
                "Reservation code must follow the BR-XXXX format.",
                "Rezervasiya kodu BR-XXXX formatında olmalıdır.",
                language));
        }

        if (string.IsNullOrWhiteSpace(request.Contact) || request.Contact.Trim().Length < 5)
        {
            summary.AddError(nameof(request.Contact), LocalizedText.Pick(
                "Contact verification (email or phone) is required to cancel a reservation.",
                "Rezervasiyanı ləğv etmək üçün əlaqə məlumatı (e-poçt və ya telefon) tələb olunur.",
                language));
        }

        return Task.FromResult(summary);
    }
}
