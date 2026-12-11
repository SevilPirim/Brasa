// File: Services/Implementations/ReservationService.cs
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Data;
using Brasa.Domain.Entities;
using Brasa.Domain.Enums;
using Brasa.Services.Common;
using Brasa.Services.DTOs;
using Brasa.Services.Interfaces;
using Brasa.Services.Validators;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;

namespace Brasa.Services.Implementations;

/// <summary>
/// Implements floor-plan availability evaluation, transactional booking with conflict retries,
/// cancellation, and RFC 5545 ICS calendar export.
/// </summary>
public sealed class ReservationService : IReservationService
{
    private const int MaxBookingRetries = 3;
    private readonly BrasaDbContext _db;
    private readonly AppSettingsReader _settingsReader;
    private readonly IRequestValidator<CreateReservationRequest> _createValidator;
    private readonly IRequestValidator<CancelReservationRequest> _cancelValidator;
    private readonly IAuditService _auditService;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ReservationService> _logger;

    /// <summary>
    /// Initializes a new <see cref="ReservationService"/>.
    /// </summary>
    public ReservationService(
        BrasaDbContext db,
        AppSettingsReader settingsReader,
        IRequestValidator<CreateReservationRequest> createValidator,
        IRequestValidator<CancelReservationRequest> cancelValidator,
        IAuditService auditService,
        TimeProvider timeProvider,
        ILogger<ReservationService> logger)
    {
        _db = db;
        _settingsReader = settingsReader;
        _createValidator = createValidator;
        _cancelValidator = cancelValidator;
        _auditService = auditService;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<TableLayoutDto>>> GetTablesAsync(
        Language language,
        CancellationToken cancellationToken = default)
    {
        List<RestaurantTable> tables = await _db.RestaurantTables
            .AsNoTracking()
            .Where(t => t.IsActive)
            .OrderBy(t => t.SortOrder)
            .ToListAsync(cancellationToken);

        IReadOnlyList<TableLayoutDto> result = tables
            .Select(t => new TableLayoutDto(
                t.Id,
                t.Code,
                t.GetName(language),
                t.NameEn,
                t.NameAz,
                t.Area,
                t.Capacity,
                t.FloorPlanX,
                t.FloorPlanY,
                t.FloorPlanWidth,
                t.FloorPlanHeight,
                t.Shape,
                t.SortOrder))
            .ToList();

        return Result<IReadOnlyList<TableLayoutDto>>.Success(result);
    }

    /// <inheritdoc />
    public async Task<Result<ReservationAvailabilityResponseDto>> GetAvailabilityAsync(
        ReservationAvailabilityQuery query,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        BrasaOperationalSettings settings = await _settingsReader.GetAsync(cancellationToken);
        DateTimeOffset nowLocal = _timeProvider.GetLocalNow();
        DateOnly today = DateOnly.FromDateTime(nowLocal.DateTime);
        DateOnly maxDate = today.AddDays(settings.BookingDaysAhead);

        if (query.Date < today || query.Date > maxDate)
        {
            return Result<ReservationAvailabilityResponseDto>.ValidationFailure(
                nameof(query.Date),
                LocalizedText.Pick(
                    $"Date must be within the next {settings.BookingDaysAhead} days.",
                    $"Tarix növbəti {settings.BookingDaysAhead} gün ərzində olmalıdır.",
                    language));
        }

        if (query.Guests is < 1 or > 12)
        {
            return Result<ReservationAvailabilityResponseDto>.ValidationFailure(
                nameof(query.Guests),
                LocalizedText.Pick(
                    "Party size must be between 1 and 12 guests.",
                    "Qonaq sayı 1 ilə 12 arasında olmalıdır.",
                    language));
        }

        IReadOnlyList<TimeSpan> allSlots = ReservationSlotRules.GetValidSlots(settings.SlotStepMinutes);
        if (!allSlots.Contains(query.TimeSlot))
        {
            return Result<ReservationAvailabilityResponseDto>.ValidationFailure(
                nameof(query.TimeSlot),
                LocalizedText.Pick(
                    "Please choose a valid lunch (12:30-14:00) or dinner (18:00-21:30) slot.",
                    "Zəhmət olmasa nahar (12:30-14:00) və ya şam (18:00-21:30) üçün uyğun saat seçin.",
                    language));
        }

        List<RestaurantTable> tables = await _db.RestaurantTables
            .AsNoTracking()
            .OrderBy(t => t.SortOrder)
            .ToListAsync(cancellationToken);

        HashSet<int> bookedTableIds = await GetBookedTableIdsAsync(query.Date, query.TimeSlot, cancellationToken);
        bool isPrivateDining = query.Guests >= settings.PrivateDiningMinGuests;

        List<TableAvailabilityDto> tableDtos = tables
            .Select(t =>
            {
                TableAvailabilityStatus status = EvaluateTableStatus(t, bookedTableIds, query.Guests);
                return new TableAvailabilityDto(
                    t.Id,
                    t.Code,
                    t.GetName(language),
                    t.Area,
                    t.Capacity,
                    t.FloorPlanX,
                    t.FloorPlanY,
                    t.FloorPlanWidth,
                    t.FloorPlanHeight,
                    t.Shape,
                    status,
                    status == TableAvailabilityStatus.Free);
            })
            .ToList();

        RestaurantTable? suggested = isPrivateDining
            ? null
            : PickBestTable(tables, bookedTableIds, query.Guests, query.Area);

        List<string> openSlots = allSlots
            .Where(s => query.Date > today || s > nowLocal.TimeOfDay)
            .Select(s => s.ToString(@"hh\:mm", CultureInfo.InvariantCulture))
            .ToList();

        decimal perGuest = Money.Pick(settings.CounterPriceUsd, settings.CounterPriceAzn, language);
        decimal totalCounter = perGuest * query.Guests;

        return Result<ReservationAvailabilityResponseDto>.Success(new ReservationAvailabilityResponseDto(
            query.Date,
            query.TimeSlot,
            query.TimeSlot.ToString(@"hh\:mm", CultureInfo.InvariantCulture),
            query.Guests,
            isPrivateDining,
            perGuest,
            Money.Format(perGuest, language),
            totalCounter,
            Money.Format(totalCounter, language),
            openSlots,
            suggested?.Id,
            suggested?.Code,
            tableDtos));
    }

    /// <inheritdoc />
    public async Task<Result<ReservationDto>> CreateAsync(
        CreateReservationRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        Result<ReservationDto> result = await CreateForCustomerAsync(null, request, language, cancellationToken);
        if (result.IsSuccess && result.Value is not null)
        {
            await _auditService.LogAsync(
                action: "PublicReservationCreated",
                entityName: nameof(Reservation),
                entityId: result.Value.Code,
                details: new
                {
                    reservationId = result.Value.Id,
                    result.Value.Date,
                    timeSlot = result.Value.FormattedTimeSlot,
                    result.Value.Guests,
                    result.Value.Area,
                    result.Value.IsPrivateDining
                },
                saveChanges: true,
                cancellationToken: cancellationToken);
        }

        return result;
    }

    /// <inheritdoc />
    public async Task<Result<ReservationDto>> CreateForCustomerAsync(
        int? customerUserId,
        CreateReservationRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        ValidationSummary validation = await _createValidator.ValidateAsync(request, language, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<ReservationDto>.ValidationFailure(validation.ToDictionary(), validation.GetSummaryMessage(language));
        }

        BrasaOperationalSettings settings = await _settingsReader.GetAsync(cancellationToken);
        bool isPrivateDining = request.Guests >= settings.PrivateDiningMinGuests;

        IExecutionStrategy strategy = _db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            for (int attempt = 1; attempt <= MaxBookingRetries; attempt++)
            {
                await using IDbContextTransaction tx = await _db.Database.BeginTransactionAsync(
                    IsolationLevel.ReadCommitted,
                    cancellationToken);

                try
                {
                    List<RestaurantTable> tables = await _db.RestaurantTables
                        .AsNoTracking()
                        .OrderBy(t => t.SortOrder)
                        .ToListAsync(cancellationToken);

                    HashSet<int> bookedIds = await GetBookedTableIdsAsync(request.Date, request.TimeSlot, cancellationToken);

                    RestaurantTable? selectedTable = null;
                    DiningArea effectiveArea = request.Area;

                    if (isPrivateDining)
                    {
                        effectiveArea = DiningArea.MainHall;
                    }
                    else if (request.TableId.HasValue)
                    {
                        selectedTable = tables.FirstOrDefault(t => t.Id == request.TableId.Value);
                        if (selectedTable is null)
                        {
                            await tx.RollbackAsync(cancellationToken);
                            return Result<ReservationDto>.NotFound(
                                LocalizedText.Pick("Selected table was not found.", "Seçilmiş masa tapılmadı.", language),
                                "TABLE_NOT_FOUND");
                        }

                        TableAvailabilityStatus tableStatus = EvaluateTableStatus(selectedTable, bookedIds, request.Guests);
                        if (tableStatus == TableAvailabilityStatus.Booked)
                        {
                            await tx.RollbackAsync(cancellationToken);
                            return Result<ReservationDto>.Conflict(
                                LocalizedText.Pick(
                                    "This table is already booked for the selected date and time.",
                                    "Bu masa seçilmiş tarix və saat üçün artıq rezerv edilib.",
                                    language),
                                "TABLE_ALREADY_BOOKED");
                        }

                        if (tableStatus != TableAvailabilityStatus.Free)
                        {
                            await tx.RollbackAsync(cancellationToken);
                            return Result<ReservationDto>.ValidationFailure(
                                nameof(request.TableId),
                                DescribeNonFreeStatus(tableStatus, selectedTable, request.Guests, language));
                        }

                        effectiveArea = selectedTable.Area;
                    }
                    else
                    {
                        selectedTable = PickBestTable(tables, bookedIds, request.Guests, request.Area, strictArea: true);
                        if (selectedTable is null)
                        {
                            await tx.RollbackAsync(cancellationToken);
                            return Result<ReservationDto>.Conflict(
                                LocalizedText.Pick(
                                    "No suitable table is available in the chosen area for that time slot.",
                                    "Seçilmiş zonada bu saat üçün uyğun boş masa yoxdur.",
                                    language),
                                "NO_TABLE_AVAILABLE");
                        }

                        effectiveArea = selectedTable.Area;
                    }

                    bool isCounterTasting = effectiveArea == DiningArea.Counter ||
                        (request.IsCounterTasting && effectiveArea == DiningArea.Counter);

                    decimal tastingUsd = isCounterTasting ? settings.CounterPriceUsd * request.Guests : 0m;
                    decimal tastingAzn = isCounterTasting ? settings.CounterPriceAzn * request.Guests : 0m;

                    var entity = new Reservation
                    {
                        Code = CodeGenerator.GenerateReservationCode(),
                        TableId = selectedTable?.Id,
                        Date = request.Date,
                        TimeSlot = request.TimeSlot,
                        Guests = request.Guests,
                        Area = effectiveArea,
                        IsPrivateDining = isPrivateDining,
                        IsCounterTasting = isCounterTasting,
                        TastingPriceUsd = tastingUsd,
                        TastingPriceAzn = tastingAzn,
                        GuestName = request.GuestName.Trim(),
                        Contact = request.Contact.Trim(),
                        Occasion = string.IsNullOrWhiteSpace(request.Occasion) ? null : request.Occasion.Trim(),
                        Requests = string.IsNullOrWhiteSpace(request.Requests) ? null : request.Requests.Trim(),
                        Status = ReservationStatus.Confirmed,
                        Language = language,
                        CustomerUserId = customerUserId
                    };

                    _db.Reservations.Add(entity);
                    await _db.SaveChangesAsync(cancellationToken);
                    await tx.CommitAsync(cancellationToken);

                    return Result<ReservationDto>.Success(MapReservation(entity, selectedTable, language));
                }
                catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
                {
                    await tx.RollbackAsync(cancellationToken);
                    _db.ChangeTracker.Clear();

                    bool isTableConflict = ex.InnerException?.Message.Contains(
                        "IX_Reservations_Table_Date_TimeSlot_Active",
                        StringComparison.OrdinalIgnoreCase) == true;

                    if (isTableConflict && request.TableId.HasValue)
                    {
                        return Result<ReservationDto>.Conflict(
                            LocalizedText.Pick(
                                "That table was just booked by another guest. Please pick another table.",
                                "Bu masa indicə başqa qonaq tərəfindən rezerv edildi. Zəhmət olmasa başqa masa seçin.",
                                language),
                            "TABLE_BOOKING_RACE");
                    }

                    _logger.LogWarning(
                        ex,
                        "Reservation unique constraint conflict on attempt {Attempt}/{MaxAttempts}. Retrying.",
                        attempt,
                        MaxBookingRetries);

                    if (attempt == MaxBookingRetries)
                    {
                        return Result<ReservationDto>.Conflict(
                            LocalizedText.Pick(
                                "Could not complete reservation due to high demand. Please try again.",
                                "Yüksək tələbat səbəbindən rezervasiya tamamlana bilmədi. Zəhmət olmasa yenidən cəhd edin.",
                                language),
                            "RESERVATION_CONFLICT");
                    }
                }
            }

            return Result<ReservationDto>.Conflict(
                LocalizedText.Pick(
                    "Unable to complete reservation.",
                    "Rezervasiyanı tamamlamaq mümkün olmadı.",
                    language),
                "RESERVATION_CONFLICT");
        });
    }

    /// <inheritdoc />
    public async Task<Result<ReservationDto>> GetByCodeAsync(
        string code,
        Language language,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return Result<ReservationDto>.NotFound(
                LocalizedText.Pick("Reservation not found.", "Rezervasiya tapılmadı.", language),
                "RESERVATION_NOT_FOUND");
        }

        string normalized = code.Trim().ToUpperInvariant();
        Reservation? reservation = await _db.Reservations
            .AsNoTracking()
            .Include(r => r.Table)
            .FirstOrDefaultAsync(r => r.Code == normalized, cancellationToken);

        if (reservation is null)
        {
            return Result<ReservationDto>.NotFound(
                LocalizedText.Pick("Reservation not found.", "Rezervasiya tapılmadı.", language),
                "RESERVATION_NOT_FOUND");
        }

        return Result<ReservationDto>.Success(MapReservation(reservation, reservation.Table, language));
    }

    /// <inheritdoc />
    public async Task<Result<ReservationDto>> CancelAsync(
        CancelReservationRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        ValidationSummary validation = await _cancelValidator.ValidateAsync(request, language, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<ReservationDto>.ValidationFailure(validation.ToDictionary(), validation.GetSummaryMessage(language));
        }

        string normalizedCode = request.Code.Trim().ToUpperInvariant();
        Reservation? reservation = await _db.Reservations
            .Include(r => r.Table)
            .FirstOrDefaultAsync(r => r.Code == normalizedCode, cancellationToken);

        if (reservation is null)
        {
            return Result<ReservationDto>.NotFound(
                LocalizedText.Pick("Reservation code was not found.", "Rezervasiya kodu tapılmadı.", language),
                "RESERVATION_NOT_FOUND");
        }

        if (reservation.CustomerUserId.HasValue)
        {
            return Result<ReservationDto>.Failure(
                LocalizedText.Pick(
                    "Account reservations must be cancelled from your authenticated customer account.",
                    "Hesaba bağlı rezervasiyalar yalnız daxil olmuş müştəri hesabından ləğv edilə bilər.",
                    language),
                ErrorKind.Forbidden,
                "CUSTOMER_AUTH_REQUIRED_FOR_CANCEL");
        }

        if (string.IsNullOrWhiteSpace(request.Contact) ||
            !string.Equals(reservation.Contact.Trim(), request.Contact.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            return Result<ReservationDto>.Failure(
                LocalizedText.Pick(
                    "Contact details do not match this reservation.",
                    "Əlaqə məlumatları bu rezervasiya ilə uyğun gəlmir.",
                    language),
                ErrorKind.Forbidden,
                "RESERVATION_CONTACT_MISMATCH");
        }

        if (reservation.Status == ReservationStatus.Cancelled)
        {
            return Result<ReservationDto>.Success(MapReservation(reservation, reservation.Table, language));
        }

        if (reservation.Status is ReservationStatus.Completed or ReservationStatus.NoShow)
        {
            return Result<ReservationDto>.Conflict(
                LocalizedText.Pick(
                    "Past or completed reservations cannot be cancelled.",
                    "Tamamlanmış rezervasiyalar ləğv edilə bilməz.",
                    language),
                "RESERVATION_ALREADY_FINALIZED");
        }

        reservation.Status = ReservationStatus.Cancelled;

        await _auditService.LogAsync(
            action: "PublicReservationCancelled",
            entityName: nameof(Reservation),
            entityId: reservation.Code,
            details: new { reservationId = reservation.Id, guestName = reservation.GuestName },
            saveChanges: false,
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);

        return Result<ReservationDto>.Success(MapReservation(reservation, reservation.Table, language));
    }

    /// <inheritdoc />
    public async Task<Result<(string FileName, string Content)>> BuildIcsAsync(
        string code,
        Language language,
        CancellationToken cancellationToken = default)
    {
        Result<ReservationDto> found = await GetByCodeAsync(code, language, cancellationToken);
        if (found.IsFailure || found.Value is null)
        {
            return Result<(string FileName, string Content)>.NotFound(
                found.ErrorMessage ?? "Reservation not found.",
                found.ErrorCode ?? "RESERVATION_NOT_FOUND");
        }

        ReservationDto dto = found.Value;
        RestaurantInfo? info = await _db.RestaurantInfos.AsNoTracking().FirstOrDefaultAsync(cancellationToken);

        DateTime startLocal = dto.Date.ToDateTime(TimeOnly.FromTimeSpan(dto.TimeSlot));
        DateTime endLocal = startLocal.AddHours(2);
        DateTime nowUtc = _timeProvider.GetUtcNow().UtcDateTime;

        string location = info?.GetAddress(language) ?? "BRASA Open-Fire Dining";
        string summary = language == Language.Az
            ? $"BRASA Masa Rezervasiyası ({dto.Code})"
            : $"BRASA Table Reservation ({dto.Code})";

        string description = language == Language.Az
            ? $"Kod: {dto.Code} | Qonaqlar: {dto.Guests} | Masa: {dto.TableCode ?? "Fərdi Zal"}"
            : $"Code: {dto.Code} | Guests: {dto.Guests} | Table: {dto.TableCode ?? "Private Dining"}";

        var sb = new StringBuilder();
        sb.Append("BEGIN:VCALENDAR\r\n");
        sb.Append("VERSION:2.0\r\n");
        sb.Append("PRODID:-//BRASA//Reservation//EN\r\n");
        sb.Append("CALSCALE:GREGORIAN\r\n");
        sb.Append("METHOD:PUBLISH\r\n");
        sb.Append("BEGIN:VEVENT\r\n");
        sb.Append($"UID:{dto.Code}@brasa-hearth.example\r\n");
        sb.Append($"DTSTAMP:{nowUtc:yyyyMMdd'T'HHmmss'Z'}\r\n");
        sb.Append($"DTSTART:{startLocal:yyyyMMdd'T'HHmmss}\r\n");
        sb.Append($"DTEND:{endLocal:yyyyMMdd'T'HHmmss}\r\n");
        sb.Append($"SUMMARY:{EscapeIcs(summary)}\r\n");
        sb.Append($"LOCATION:{EscapeIcs(location)}\r\n");
        sb.Append($"DESCRIPTION:{EscapeIcs(description)}\r\n");
        sb.Append($"STATUS:{(dto.Status == ReservationStatus.Cancelled ? "CANCELLED" : "CONFIRMED")}\r\n");
        sb.Append("END:VEVENT\r\n");
        sb.Append("END:VCALENDAR\r\n");

        return Result<(string FileName, string Content)>.Success(($"brasa-{dto.Code}.ics", sb.ToString()));
    }

    private async Task<HashSet<int>> GetBookedTableIdsAsync(
        DateOnly date,
        TimeSpan timeSlot,
        CancellationToken cancellationToken)
    {
        List<int> ids = await _db.Reservations
            .AsNoTracking()
            .Where(r => r.Date == date &&
                        r.TimeSlot == timeSlot &&
                        r.Status != ReservationStatus.Cancelled &&
                        r.TableId != null)
            .Select(r => r.TableId!.Value)
            .ToListAsync(cancellationToken);

        return ids.ToHashSet();
    }

    private static TableAvailabilityStatus EvaluateTableStatus(
        RestaurantTable table,
        IReadOnlySet<int> bookedTableIds,
        int guests)
    {
        if (!table.IsActive)
        {
            return TableAvailabilityStatus.Inactive;
        }

        if (bookedTableIds.Contains(table.Id))
        {
            return TableAvailabilityStatus.Booked;
        }

        if (guests > table.Capacity)
        {
            return TableAvailabilityStatus.TooSmall;
        }

        // Prevent 1-4 guests from tying up disproportionately oversized tables (4+ empty seats wasted).
        if (table.Capacity - guests >= 4)
        {
            return TableAvailabilityStatus.TooBig;
        }

        return TableAvailabilityStatus.Free;
    }

    private static RestaurantTable? PickBestTable(
        IEnumerable<RestaurantTable> tables,
        IReadOnlySet<int> bookedTableIds,
        int guests,
        DiningArea? preferredArea,
        bool strictArea = false)
    {
        IEnumerable<RestaurantTable> candidates = tables
            .Where(t => EvaluateTableStatus(t, bookedTableIds, guests) == TableAvailabilityStatus.Free);

        if (strictArea && preferredArea.HasValue)
        {
            candidates = candidates.Where(t => t.Area == preferredArea.Value);
        }

        return candidates
            .OrderBy(t => preferredArea.HasValue && t.Area == preferredArea.Value ? 0 : 1)
            .ThenBy(t => t.Capacity - guests)
            .ThenBy(t => t.SortOrder)
            .FirstOrDefault();
    }

    private static string DescribeNonFreeStatus(
        TableAvailabilityStatus status,
        RestaurantTable table,
        int guests,
        Language language) => status switch
        {
            TableAvailabilityStatus.TooSmall => LocalizedText.Pick(
                $"Table {table.Code} seats {table.Capacity}, which is too small for {guests} guests.",
                $"{table.Code} masası {table.Capacity} nəfərlikdir və {guests} qonaq üçün kiçikdir.",
                language),
            TableAvailabilityStatus.TooBig => LocalizedText.Pick(
                $"Table {table.Code} ({table.Capacity} seats) is reserved for larger parties.",
                $"{table.Code} masası ({table.Capacity} yer) daha böyük qruplar üçün nəzərdə tutulub.",
                language),
            TableAvailabilityStatus.Inactive => LocalizedText.Pick(
                $"Table {table.Code} is currently unavailable.",
                $"{table.Code} masası hazırda aktiv deyil.",
                language),
            _ => LocalizedText.Pick("Selected table is not available.", "Seçilmiş masa uyğun deyil.", language)
        };

    internal static ReservationDto MapReservation(
        Reservation reservation,
        RestaurantTable? table,
        Language language)
    {
        string notice = reservation.IsPrivateDining
            ? LocalizedText.Pick(
                "Private dining request received (9+ guests). Our host team will confirm seating setup shortly.",
                "Fərdi zal müraciətiniz qəbul edildi (9+ qonaq). Komandamız yerləşdirməni tezliklə təsdiqləyəcək.",
                language)
            : reservation.IsCounterTasting
                ? LocalizedText.Pick(
                    "Chef's Counter 7-course tasting experience confirmed.",
                    "Aşpaz Tezgahı 7 mərhələli dadım menyusu rezervasiyası təsdiqləndi.",
                    language)
                : LocalizedText.Pick(
                    "Your table reservation is confirmed.",
                    "Masa rezervasiyanız təsdiqləndi.",
                    language);

        return new ReservationDto(
            reservation.Id,
            reservation.Code,
            reservation.Date,
            reservation.TimeSlot,
            reservation.FormattedTimeSlot,
            reservation.Guests,
            reservation.Area,
            reservation.TableId,
            table?.Code,
            table?.GetName(language),
            reservation.IsPrivateDining,
            reservation.IsCounterTasting,
            reservation.GetTastingPrice(language),
            reservation.GetFormattedTastingPrice(language),
            reservation.TastingPriceUsd,
            reservation.TastingPriceAzn,
            reservation.GuestName,
            reservation.Contact,
            reservation.Occasion,
            reservation.Requests,
            reservation.Status,
            reservation.Language,
            reservation.CreatedAtUtc,
            notice);
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException ex) =>
        ex.InnerException is SqlException sqlEx && (sqlEx.Number == 2601 || sqlEx.Number == 2627);

    private static string EscapeIcs(string value) =>
        value
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace(";", "\\;", StringComparison.Ordinal)
            .Replace(",", "\\,", StringComparison.Ordinal)
            .Replace("\r\n", "\\n", StringComparison.Ordinal)
            .Replace("\n", "\\n", StringComparison.Ordinal);
}
