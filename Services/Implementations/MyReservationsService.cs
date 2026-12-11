// File: Services/Implementations/MyReservationsService.cs
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Data;
using Brasa.Domain.Entities;
using Brasa.Domain.Enums;
using Brasa.Services.Common;
using Brasa.Services.DTOs;
using Brasa.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Brasa.Services.Implementations;

/// <summary>
/// Manages authenticated customer reservations using <see cref="IReservationService"/> rules
/// and enforcing 2h normal / 24h private-dining self-cancellation windows.
/// </summary>
public sealed class MyReservationsService : IMyReservationsService
{
    private readonly BrasaDbContext _db;
    private readonly IReservationService _reservationService;
    private readonly AppSettingsReader _settingsReader;
    private readonly IAuditService _auditService;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new <see cref="MyReservationsService"/>.
    /// </summary>
    public MyReservationsService(
        BrasaDbContext db,
        IReservationService reservationService,
        AppSettingsReader settingsReader,
        IAuditService auditService,
        TimeProvider timeProvider)
    {
        _db = db;
        _reservationService = reservationService;
        _settingsReader = settingsReader;
        _auditService = auditService;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task<Result<MyReservationDto>> CreateAsync(
        int userId,
        CreateMyReservationRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        ApplicationUser? user = await _db.Users
            .AsNoTracking()
            .Include(u => u.CustomerProfile)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user is null)
        {
            return Result<MyReservationDto>.NotFound(
                LocalizedText.Pick("Customer account was not found.", "Müştəri hesabı tapılmadı.", language),
                "USER_NOT_FOUND");
        }

        string guestName = !string.IsNullOrWhiteSpace(request.GuestName)
            ? request.GuestName.Trim()
            : user.FullName;

        string contact = !string.IsNullOrWhiteSpace(request.Contact)
            ? request.Contact.Trim()
            : !string.IsNullOrWhiteSpace(user.CustomerProfile?.Phone)
                ? user.CustomerProfile.Phone!
                : user.Email ?? user.UserName ?? string.Empty;

        var innerRequest = new CreateReservationRequest
        {
            Date = request.Date,
            TimeSlot = request.TimeSlot,
            Guests = request.Guests,
            Area = request.Area,
            TableId = request.TableId,
            IsCounterTasting = request.IsCounterTasting,
            GuestName = guestName,
            Contact = contact,
            Occasion = request.Occasion,
            Requests = request.Requests
        };

        Result<ReservationDto> created = await _reservationService.CreateForCustomerAsync(
            userId,
            innerRequest,
            language,
            cancellationToken);

        if (created.IsFailure || created.Value is null)
        {
            return Result<MyReservationDto>.Failure(
                created.ErrorMessage ?? LocalizedText.Pick(
                    "Could not create reservation.",
                    "Rezervasiya yaratmaq mümkün olmadı.",
                    language),
                created.ErrorKind,
                created.ErrorCode);
        }

        BrasaOperationalSettings settings = await _settingsReader.GetAsync(cancellationToken);

        await _auditService.LogAsync(
            action: "CustomerReservationCreated",
            entityName: nameof(Reservation),
            entityId: created.Value.Code,
            details: new
            {
                created.Value.Code,
                created.Value.Date,
                timeSlot = created.Value.FormattedTimeSlot,
                created.Value.Guests,
                created.Value.IsPrivateDining
            },
            saveChanges: true,
            cancellationToken: cancellationToken);

        int windowHours = created.Value.IsPrivateDining
            ? settings.PrivateDiningCancelWindowHours
            : settings.CancelWindowHours;

        bool canCancel = EvaluateCanCancel(
            created.Value.Status,
            created.Value.Date,
            created.Value.TimeSlot,
            windowHours,
            _timeProvider.GetLocalNow().DateTime);

        return Result<MyReservationDto>.Success(new MyReservationDto(
            Reservation: created.Value,
            CanCancel: canCancel,
            CancelWindowHoursRequired: windowHours,
            CancelledAtUtc: null,
            CancelReason: null));
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<MyReservationDto>>> ListAsync(
        int userId,
        string? filter,
        Language language,
        CancellationToken cancellationToken = default)
    {
        BrasaOperationalSettings settings = await _settingsReader.GetAsync(cancellationToken);
        DateTime nowLocal = _timeProvider.GetLocalNow().DateTime;

        List<Reservation> rows = await _db.Reservations
            .AsNoTracking()
            .Include(r => r.Table)
            .Where(r => r.CustomerUserId == userId)
            .ToListAsync(cancellationToken);

        string normalizedFilter = string.IsNullOrWhiteSpace(filter) ? "all" : filter.Trim().ToLowerInvariant();
        if (normalizedFilter is not ("all" or "upcoming" or "past" or "cancelled"))
        {
            return Result<IReadOnlyList<MyReservationDto>>.ValidationFailure(
                nameof(filter),
                LocalizedText.Pick(
                    "Filter must be one of: all, upcoming, past, cancelled.",
                    "Filtr bunlardan biri olmalıdır: all, upcoming, past, cancelled.",
                    language));
        }

        IEnumerable<Reservation> filtered = normalizedFilter switch
        {
            "cancelled" => rows
                .Where(r => r.Status == ReservationStatus.Cancelled)
                .OrderByDescending(r => r.CancelledAtUtc ?? r.Date.ToDateTime(TimeOnly.FromTimeSpan(r.TimeSlot))),
            "upcoming" => rows
                .Where(r => r.Status == ReservationStatus.Confirmed &&
                            r.Date.ToDateTime(TimeOnly.FromTimeSpan(r.TimeSlot)) >= nowLocal)
                .OrderBy(r => r.Date)
                .ThenBy(r => r.TimeSlot),
            "past" => rows
                .Where(r => r.Status != ReservationStatus.Cancelled &&
                            (r.Status is ReservationStatus.Completed or ReservationStatus.NoShow ||
                             r.Date.ToDateTime(TimeOnly.FromTimeSpan(r.TimeSlot)) < nowLocal))
                .OrderByDescending(r => r.Date)
                .ThenByDescending(r => r.TimeSlot),
            _ => rows
                .OrderByDescending(r => r.Date)
                .ThenByDescending(r => r.TimeSlot)
        };

        IReadOnlyList<MyReservationDto> dtos = filtered
            .Select(r => ProjectMyReservation(r, settings, nowLocal, language))
            .ToList();

        return Result<IReadOnlyList<MyReservationDto>>.Success(dtos);
    }

    /// <inheritdoc />
    public async Task<Result<MyReservationDto>> GetByCodeAsync(
        int userId,
        string code,
        Language language,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return Result<MyReservationDto>.NotFound(
                LocalizedText.Pick("Reservation not found.", "Rezervasiya tapılmadı.", language),
                "RESERVATION_NOT_FOUND");
        }

        string normalizedCode = code.Trim().ToUpperInvariant();
        Reservation? reservation = await _db.Reservations
            .AsNoTracking()
            .Include(r => r.Table)
            .FirstOrDefaultAsync(r => r.Code == normalizedCode && r.CustomerUserId == userId, cancellationToken);

        if (reservation is null)
        {
            return Result<MyReservationDto>.NotFound(
                LocalizedText.Pick("Reservation was not found.", "Rezervasiya tapılmadı.", language),
                "RESERVATION_NOT_FOUND");
        }

        BrasaOperationalSettings settings = await _settingsReader.GetAsync(cancellationToken);
        return Result<MyReservationDto>.Success(
            ProjectMyReservation(reservation, settings, _timeProvider.GetLocalNow().DateTime, language));
    }

    /// <inheritdoc />
    public async Task<Result<MyReservationDto>> CancelAsync(
        int userId,
        string code,
        CancelMyReservationRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(code))
        {
            return Result<MyReservationDto>.NotFound(
                LocalizedText.Pick("Reservation not found.", "Rezervasiya tapılmadı.", language),
                "RESERVATION_NOT_FOUND");
        }

        string normalizedCode = code.Trim().ToUpperInvariant();
        Reservation? reservation = await _db.Reservations
            .Include(r => r.Table)
            .FirstOrDefaultAsync(r => r.Code == normalizedCode && r.CustomerUserId == userId, cancellationToken);

        if (reservation is null)
        {
            return Result<MyReservationDto>.NotFound(
                LocalizedText.Pick("Reservation was not found.", "Rezervasiya tapılmadı.", language),
                "RESERVATION_NOT_FOUND");
        }

        if (reservation.Status == ReservationStatus.Cancelled)
        {
            return Result<MyReservationDto>.Conflict(
                LocalizedText.Pick(
                    "This reservation is already cancelled.",
                    "Bu rezervasiya artıq ləğv edilib.",
                    language),
                "RESERVATION_ALREADY_CANCELLED");
        }

        if (reservation.Status != ReservationStatus.Confirmed)
        {
            return Result<MyReservationDto>.Conflict(
                LocalizedText.Pick(
                    "Completed or past reservations cannot be cancelled.",
                    "Tamamlanmış və ya keçmiş rezervasiyalar ləğv edilə bilməz.",
                    language),
                "RESERVATION_NOT_CANCELLABLE");
        }

        BrasaOperationalSettings settings = await _settingsReader.GetAsync(cancellationToken);
        int requiredHours = reservation.IsPrivateDining
            ? settings.PrivateDiningCancelWindowHours
            : settings.CancelWindowHours;

        DateTime startLocal = reservation.Date.ToDateTime(TimeOnly.FromTimeSpan(reservation.TimeSlot));
        DateTime nowLocal = _timeProvider.GetLocalNow().DateTime;

        if (!EvaluateCanCancel(reservation.Status, reservation.Date, reservation.TimeSlot, requiredHours, nowLocal))
        {
            string message = reservation.IsPrivateDining
                ? LocalizedText.Pick(
                    $"Private dining reservations must be cancelled at least {requiredHours} hours before arrival. Please contact BRASA staff.",
                    $"Fərdi zal rezervasiyaları gəlişdən ən azı {requiredHours} saat əvvəl ləğv edilməlidir. Zəhmət olmasa BRASA ilə əlaqə saxlayın.",
                    language)
                : LocalizedText.Pick(
                    $"Reservations can only be cancelled at least {requiredHours} hours before the scheduled slot.",
                    $"Rezervasiya yalnız təyin olunmuş vaxtdan ən azı {requiredHours} saat əvvəl ləğv edilə bilər.",
                    language);

            return Result<MyReservationDto>.ValidationFailure(
                "Code",
                message,
                "CANCEL_WINDOW_EXPIRED");
        }

        DateTime utcNow = _timeProvider.GetUtcNow().UtcDateTime;
        reservation.Status = ReservationStatus.Cancelled;
        reservation.CancelledAtUtc = utcNow;
        reservation.CancelReason = string.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason.Trim();
        reservation.CancelledByUserId = userId;

        await _auditService.LogAsync(
            action: "CustomerReservationCancelled",
            entityName: nameof(Reservation),
            entityId: reservation.Code,
            details: new { reservation.Code, reason = reservation.CancelReason },
            saveChanges: false,
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);

        return Result<MyReservationDto>.Success(
            ProjectMyReservation(reservation, settings, nowLocal, language));
    }

    /// <inheritdoc />
    public async Task<Result<(string FileName, string Content)>> BuildIcsAsync(
        int userId,
        string code,
        Language language,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return Result<(string FileName, string Content)>.NotFound(
                LocalizedText.Pick("Reservation not found.", "Rezervasiya tapılmadı.", language),
                "RESERVATION_NOT_FOUND");
        }

        string normalizedCode = code.Trim().ToUpperInvariant();
        bool owned = await _db.Reservations
            .AsNoTracking()
            .AnyAsync(r => r.Code == normalizedCode && r.CustomerUserId == userId, cancellationToken);

        if (!owned)
        {
            return Result<(string FileName, string Content)>.NotFound(
                LocalizedText.Pick("Reservation was not found.", "Rezervasiya tapılmadı.", language),
                "RESERVATION_NOT_FOUND");
        }

        return await _reservationService.BuildIcsAsync(normalizedCode, language, cancellationToken);
    }

    private static MyReservationDto ProjectMyReservation(
        Reservation reservation,
        BrasaOperationalSettings settings,
        DateTime nowLocal,
        Language language)
    {
        int windowHours = reservation.IsPrivateDining
            ? settings.PrivateDiningCancelWindowHours
            : settings.CancelWindowHours;

        bool canCancel = EvaluateCanCancel(
            reservation.Status,
            reservation.Date,
            reservation.TimeSlot,
            windowHours,
            nowLocal);

        return new MyReservationDto(
            Reservation: ReservationService.MapReservation(reservation, reservation.Table, language),
            CanCancel: canCancel,
            CancelWindowHoursRequired: windowHours,
            CancelledAtUtc: reservation.CancelledAtUtc,
            CancelReason: reservation.CancelReason);
    }

    private static bool EvaluateCanCancel(
        ReservationStatus status,
        DateOnly date,
        TimeSpan slot,
        int requiredHours,
        DateTime nowLocal)
    {
        if (status != ReservationStatus.Confirmed)
        {
            return false;
        }

        DateTime startLocal = date.ToDateTime(TimeOnly.FromTimeSpan(slot));
        return startLocal - nowLocal >= TimeSpan.FromHours(requiredHours);
    }
}
