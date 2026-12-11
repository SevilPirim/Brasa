// File: Services/Implementations/AdminReservationsApiService.cs
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Data;
using Brasa.Domain.Entities;
using Brasa.Domain.Enums;
using Brasa.Services.Common;
using Brasa.Services.DTOs;
using Brasa.Services.Interfaces;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Brasa.Services.Implementations;

/// <summary>
/// Admin REST API service for reservation filtering, manual guest booking, status control, table reassignment, and cancellation.
/// </summary>
public sealed class AdminReservationsApiService : IAdminReservationsApiService
{
    private readonly BrasaDbContext _db;
    private readonly IReservationService _reservationService;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditService _auditService;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new <see cref="AdminReservationsApiService"/>.
    /// </summary>
    public AdminReservationsApiService(
        BrasaDbContext db,
        IReservationService reservationService,
        ICurrentUser currentUser,
        IAuditService auditService,
        TimeProvider timeProvider)
    {
        _db = db;
        _reservationService = reservationService;
        _currentUser = currentUser;
        _auditService = auditService;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task<Result<PagedResult<AdminApiReservationDto>>> ListAsync(
        AdminReservationFilterQuery query,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (query.DateFrom.HasValue && query.DateTo.HasValue && query.DateFrom.Value > query.DateTo.Value)
        {
            return Result<PagedResult<AdminApiReservationDto>>.ValidationFailure(
                nameof(query.DateFrom),
                LocalizedText.Pick(
                    "DateFrom cannot be later than DateTo.",
                    "Başlanğıc tarixi son tarixdən sonra ola bilməz.",
                    language));
        }

        IQueryable<Reservation> q = _db.Reservations
            .AsNoTracking()
            .Include(r => r.Table);

        if (query.DateFrom.HasValue)
        {
            q = q.Where(r => r.Date >= query.DateFrom.Value);
        }

        if (query.DateTo.HasValue)
        {
            q = q.Where(r => r.Date <= query.DateTo.Value);
        }

        if (query.Status.HasValue)
        {
            q = q.Where(r => r.Status == query.Status.Value);
        }

        if (query.Area.HasValue)
        {
            q = q.Where(r => r.Area == query.Area.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Code))
        {
            string codeTerm = query.Code.Trim();
            q = q.Where(r => r.Code.Contains(codeTerm));
        }

        if (!string.IsNullOrWhiteSpace(query.Guest))
        {
            string guestTerm = query.Guest.Trim();
            q = q.Where(r => r.GuestName.Contains(guestTerm) || r.Contact.Contains(guestTerm));
        }

        if (query.PrivateDining.HasValue)
        {
            q = q.Where(r => r.IsPrivateDining == query.PrivateDining.Value);
        }

        bool desc = PagingQueryExtensions.IsDescending(query.SortDir);
        string sortBy = string.IsNullOrWhiteSpace(query.SortBy) ? "date" : query.SortBy.Trim().ToLowerInvariant();

        q = sortBy switch
        {
            "createdat" => desc ? q.OrderByDescending(r => r.CreatedAtUtc) : q.OrderBy(r => r.CreatedAtUtc),
            "guests" => desc ? q.OrderByDescending(r => r.Guests).ThenBy(r => r.Date) : q.OrderBy(r => r.Guests).ThenBy(r => r.Date),
            "status" => desc ? q.OrderByDescending(r => r.Status).ThenBy(r => r.Date) : q.OrderBy(r => r.Status).ThenBy(r => r.Date),
            _ => desc
                ? q.OrderByDescending(r => r.Date).ThenByDescending(r => r.TimeSlot)
                : q.OrderBy(r => r.Date).ThenBy(r => r.TimeSlot)
        };

        PagedResult<AdminApiReservationDto> result = await q.ToPagedResultAsync(
            query.Page,
            query.PageSize,
            r => MapAdminReservation(r, language),
            maxPageSize: 100,
            cancellationToken);

        return Result<PagedResult<AdminApiReservationDto>>.Success(result);
    }

    /// <inheritdoc />
    public async Task<Result<AdminApiReservationDto>> GetByIdAsync(
        int id,
        Language language,
        CancellationToken cancellationToken = default)
    {
        Reservation? reservation = await _db.Reservations
            .AsNoTracking()
            .Include(r => r.Table)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

        if (reservation is null)
        {
            return Result<AdminApiReservationDto>.NotFound(
                LocalizedText.Pick("Reservation was not found.", "Rezervasiya tapılmadı.", language),
                "RESERVATION_NOT_FOUND");
        }

        return Result<AdminApiReservationDto>.Success(MapAdminReservation(reservation, language));
    }

    /// <inheritdoc />
    public async Task<Result<AdminApiReservationDto>> UpdateStatusAsync(
        int id,
        UpdateAdminReservationStatusRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!Enum.IsDefined(request.Status))
        {
            return Result<AdminApiReservationDto>.ValidationFailure(
                nameof(request.Status),
                LocalizedText.Pick("Invalid reservation status.", "Yanlış rezervasiya statusu.", language));
        }

        Reservation? reservation = await _db.Reservations
            .Include(r => r.Table)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

        if (reservation is null)
        {
            return Result<AdminApiReservationDto>.NotFound(
                LocalizedText.Pick("Reservation was not found.", "Rezervasiya tapılmadı.", language),
                "RESERVATION_NOT_FOUND");
        }

        ReservationStatus previous = reservation.Status;
        if (previous == ReservationStatus.Cancelled &&
            request.Status != ReservationStatus.Cancelled &&
            reservation.TableId.HasValue)
        {
            bool conflict = await _db.Reservations.AnyAsync(r =>
                r.Id != reservation.Id &&
                r.TableId == reservation.TableId &&
                r.Date == reservation.Date &&
                r.TimeSlot == reservation.TimeSlot &&
                r.Status != ReservationStatus.Cancelled,
                cancellationToken);

            if (conflict)
            {
                return Result<AdminApiReservationDto>.Conflict(
                    LocalizedText.Pick(
                        "Cannot reactivate reservation because its table is already booked for that slot.",
                        "Bu masa həmin vaxt intervalı üçün artıq rezerv edildiyinə görə rezervasiyanı yenidən aktivləşdirmək mümkün deyil.",
                        language),
                    "TABLE_SLOT_CONFLICT");
            }
        }

        reservation.Status = request.Status;
        if (request.Status == ReservationStatus.Cancelled)
        {
            reservation.CancelledAtUtc ??= _timeProvider.GetUtcNow().UtcDateTime;
            reservation.CancelledByUserId ??= _currentUser.UserId;
            if (!string.IsNullOrWhiteSpace(request.Reason))
            {
                reservation.CancelReason = request.Reason.Trim();
            }
        }
        else if (previous == ReservationStatus.Cancelled)
        {
            reservation.CancelledAtUtc = null;
            reservation.CancelReason = null;
            reservation.CancelledByUserId = null;
        }

        await _auditService.LogAsync(
            action: "AdminReservationStatusUpdated",
            entityName: nameof(Reservation),
            entityId: reservation.Code,
            details: new { reservationId = reservation.Id, from = previous.ToString(), to = request.Status.ToString(), request.Reason },
            saveChanges: false,
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        return Result<AdminApiReservationDto>.Success(MapAdminReservation(reservation, language));
    }

    /// <inheritdoc />
    public async Task<Result<AdminApiReservationDto>> ReassignTableAsync(
        int id,
        ReassignReservationTableRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        IExecutionStrategy strategy = _db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using IDbContextTransaction tx = await _db.Database.BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                cancellationToken);

            try
            {
                Reservation? reservation = await _db.Reservations
                    .Include(r => r.Table)
                    .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

                if (reservation is null)
                {
                    await tx.RollbackAsync(cancellationToken);
                    return Result<AdminApiReservationDto>.NotFound(
                        LocalizedText.Pick("Reservation was not found.", "Rezervasiya tapılmadı.", language),
                        "RESERVATION_NOT_FOUND");
                }

                int? previousTableId = reservation.TableId;
                RestaurantTable? targetTable = null;

                if (request.TableId.HasValue)
                {
                    targetTable = await _db.RestaurantTables
                        .AsNoTracking()
                        .FirstOrDefaultAsync(t => t.Id == request.TableId.Value && t.IsActive, cancellationToken);

                    if (targetTable is null)
                    {
                        await tx.RollbackAsync(cancellationToken);
                        return Result<AdminApiReservationDto>.NotFound(
                            LocalizedText.Pick("Target table not found or inactive.", "Hədəf masa tapılmadı və ya aktiv deyil.", language),
                            "TABLE_NOT_FOUND");
                    }

                    if (!reservation.IsPrivateDining && reservation.Guests > targetTable.Capacity)
                    {
                        await tx.RollbackAsync(cancellationToken);
                        return Result<AdminApiReservationDto>.ValidationFailure(
                            nameof(request.TableId),
                            LocalizedText.Pick(
                                $"Table {targetTable.Code} seats {targetTable.Capacity} guests, insufficient for party of {reservation.Guests}.",
                                $"{targetTable.Code} masası {targetTable.Capacity} qonaq üçündür, {reservation.Guests} nəfərlik qrup üçün kifayət deyil.",
                                language));
                    }

                    if (reservation.Status != ReservationStatus.Cancelled)
                    {
                        bool slotTaken = await _db.Reservations.AnyAsync(r =>
                            r.Id != reservation.Id &&
                            r.TableId == targetTable.Id &&
                            r.Date == reservation.Date &&
                            r.TimeSlot == reservation.TimeSlot &&
                            r.Status != ReservationStatus.Cancelled,
                            cancellationToken);

                        if (slotTaken)
                        {
                            await tx.RollbackAsync(cancellationToken);
                            return Result<AdminApiReservationDto>.Conflict(
                                LocalizedText.Pick(
                                    $"Table {targetTable.Code} is already booked for {reservation.Date:yyyy-MM-dd} at {reservation.FormattedTimeSlot}.",
                                    $"{targetTable.Code} masası {reservation.Date:yyyy-MM-dd} tarixində saat {reservation.FormattedTimeSlot} üçün artıq rezerv edilib.",
                                    language),
                                "TABLE_SLOT_CONFLICT");
                        }
                    }

                    reservation.TableId = targetTable.Id;
                    reservation.Area = targetTable.Area;
                    reservation.Table = null;
                }
                else
                {
                    reservation.TableId = null;
                    reservation.Table = null;
                }

                if (request.StaffNotes is not null)
                {
                    reservation.StaffNotes = string.IsNullOrWhiteSpace(request.StaffNotes) ? null : request.StaffNotes.Trim();
                }

                await _auditService.LogAsync(
                    action: "AdminReservationTableReassigned",
                    entityName: nameof(Reservation),
                    entityId: reservation.Code,
                    details: new { reservationId = reservation.Id, fromTableId = previousTableId, toTableId = reservation.TableId },
                    saveChanges: false,
                    cancellationToken: cancellationToken);

                await _db.SaveChangesAsync(cancellationToken);
                await tx.CommitAsync(cancellationToken);

                if (targetTable is not null)
                {
                    reservation.Table = targetTable;
                }

                return Result<AdminApiReservationDto>.Success(MapAdminReservation(reservation, language));
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException sqlEx && (sqlEx.Number == 2601 || sqlEx.Number == 2627))
            {
                await tx.RollbackAsync(cancellationToken);
                return Result<AdminApiReservationDto>.Conflict(
                    LocalizedText.Pick(
                        "Table is already booked for that date and time slot.",
                        "Masa həmin tarix və vaxt intervalı üçün artıq rezerv edilib.",
                        language),
                    "TABLE_SLOT_CONFLICT");
            }
        });
    }

    /// <inheritdoc />
    public async Task<Result<AdminApiReservationDto>> CancelAsync(
        int id,
        AdminCancelReasonRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        Reservation? reservation = await _db.Reservations
            .Include(r => r.Table)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

        if (reservation is null)
        {
            return Result<AdminApiReservationDto>.NotFound(
                LocalizedText.Pick("Reservation was not found.", "Rezervasiya tapılmadı.", language),
                "RESERVATION_NOT_FOUND");
        }

        if (reservation.Status == ReservationStatus.Cancelled)
        {
            return Result<AdminApiReservationDto>.Conflict(
                LocalizedText.Pick("Reservation is already cancelled.", "Rezervasiya artıq ləğv edilib.", language),
                "RESERVATION_ALREADY_CANCELLED");
        }

        DateTime utcNow = _timeProvider.GetUtcNow().UtcDateTime;
        string? normalizedReason = string.IsNullOrWhiteSpace(request.Reason)
            ? "Cancelled by restaurant staff."
            : request.Reason.Trim();

        reservation.Status = ReservationStatus.Cancelled;
        reservation.CancelledAtUtc = utcNow;
        reservation.CancelReason = normalizedReason;
        reservation.CancelledByUserId = _currentUser.UserId;

        await _auditService.LogAsync(
            action: "AdminReservationCancelled",
            entityName: nameof(Reservation),
            entityId: reservation.Code,
            details: new { reservationId = reservation.Id, reason = normalizedReason },
            saveChanges: false,
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        return Result<AdminApiReservationDto>.Success(MapAdminReservation(reservation, language));
    }

    /// <inheritdoc />
    public async Task<Result<AdminApiReservationDto>> CreateAsync(
        AdminCreateReservationRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!Enum.IsDefined(request.Area))
        {
            return Result<AdminApiReservationDto>.ValidationFailure(
                nameof(request.Area),
                LocalizedText.Pick("Invalid dining area.", "Yanlış zal sahəsi.", language));
        }

        var innerRequest = new CreateReservationRequest
        {
            Date = request.Date,
            TimeSlot = request.TimeSlot,
            Guests = request.Guests,
            Area = request.Area,
            TableId = request.TableId,
            IsCounterTasting = request.IsCounterTasting,
            GuestName = request.GuestName,
            Contact = request.Contact,
            Occasion = request.Occasion,
            Requests = request.Requests
        };

        Result<ReservationDto> created = await _reservationService.CreateForCustomerAsync(
            request.CustomerUserId,
            innerRequest,
            language,
            cancellationToken);

        if (created.IsFailure || created.Value is null)
        {
            return Result<AdminApiReservationDto>.Failure(
                created.ErrorMessage ?? LocalizedText.Pick(
                    "Could not create reservation.",
                    "Rezervasiya yaratmaq mümkün olmadı.",
                    language),
                created.ErrorKind,
                created.ErrorCode);
        }

        Reservation? entity = await _db.Reservations
            .Include(r => r.Table)
            .FirstOrDefaultAsync(r => r.Id == created.Value.Id, cancellationToken);

        if (entity is null)
        {
            return Result<AdminApiReservationDto>.NotFound(
                LocalizedText.Pick(
                    "Created reservation could not be loaded.",
                    "Yaradılmış rezervasiya yüklənə bilmədi.",
                    language),
                "RESERVATION_NOT_FOUND");
        }

        if (!string.IsNullOrWhiteSpace(request.StaffNotes))
        {
            entity.StaffNotes = request.StaffNotes.Trim();
            await _db.SaveChangesAsync(cancellationToken);
        }

        await _auditService.LogAsync(
            action: "AdminReservationCreated",
            entityName: nameof(Reservation),
            entityId: entity.Code,
            details: new
            {
                reservationId = entity.Id,
                entity.Date,
                timeSlot = entity.FormattedTimeSlot,
                entity.Guests,
                entity.CustomerUserId
            },
            saveChanges: true,
            cancellationToken: cancellationToken);

        return Result<AdminApiReservationDto>.Success(MapAdminReservation(entity, language));
    }

    private static AdminApiReservationDto MapAdminReservation(Reservation r, Language language) =>
        new(
            Id: r.Id,
            Code: r.Code,
            Date: r.Date,
            TimeSlot: r.TimeSlot,
            FormattedTimeSlot: r.FormattedTimeSlot,
            Guests: r.Guests,
            Area: r.Area,
            TableId: r.TableId,
            TableCode: r.Table?.Code,
            TableName: r.Table?.GetName(language),
            IsPrivateDining: r.IsPrivateDining,
            IsCounterTasting: r.IsCounterTasting,
            TastingPriceUsd: r.TastingPriceUsd,
            TastingPriceAzn: r.TastingPriceAzn,
            GuestName: r.GuestName,
            Contact: r.Contact,
            CustomerUserId: r.CustomerUserId,
            Occasion: r.Occasion,
            Requests: r.Requests,
            StaffNotes: r.StaffNotes,
            Status: r.Status,
            Language: r.Language,
            CreatedAtUtc: r.CreatedAtUtc,
            CancelledAtUtc: r.CancelledAtUtc,
            CancelReason: r.CancelReason);
}
