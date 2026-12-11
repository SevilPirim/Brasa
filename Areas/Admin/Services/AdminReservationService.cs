// File: Areas/Admin/Services/AdminReservationService.cs
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Areas.Admin.Models;
using Brasa.Data;
using Brasa.Domain.Entities;
using Brasa.Domain.Enums;
using Brasa.Services.Common;
using Brasa.Services.Validators;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;

namespace Brasa.Areas.Admin.Services;

/// <summary>
/// Implements Admin reservation day-grid rendering, status updates, and conflict-checked table reassignment.
/// </summary>
public sealed class AdminReservationService : IAdminReservationService
{
    private readonly BrasaDbContext _db;
    private readonly AppSettingsReader _settingsReader;
    private readonly ILogger<AdminReservationService> _logger;

    /// <summary>
    /// Initializes a new <see cref="AdminReservationService"/>.
    /// </summary>
    public AdminReservationService(
        BrasaDbContext db,
        AppSettingsReader settingsReader,
        ILogger<AdminReservationService> logger)
    {
        _db = db;
        _settingsReader = settingsReader;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<AdminReservationsViewModel> GetReservationsAsync(
        DateOnly date,
        DiningArea? area,
        ReservationStatus? status,
        string? search,
        int page = 1,
        int pageSize = 15,
        CancellationToken cancellationToken = default)
    {
        int safePage = Math.Max(1, page);
        int safePageSize = Math.Clamp(pageSize, 5, 50);

        BrasaOperationalSettings settings = await _settingsReader.GetAsync(cancellationToken);
        IReadOnlyList<TimeSpan> slots = ReservationSlotRules.GetValidSlots(settings.SlotStepMinutes);

        List<RestaurantTable> tables = await _db.RestaurantTables
            .AsNoTracking()
            .Where(t => t.IsActive)
            .OrderBy(t => t.SortOrder)
            .ToListAsync(cancellationToken);

        List<Reservation> dayActiveReservations = await _db.Reservations
            .AsNoTracking()
            .Where(r => r.Date == date && r.Status != ReservationStatus.Cancelled && r.TableId != null)
            .ToListAsync(cancellationToken);

        Dictionary<(int TableId, TimeSpan Slot), Reservation> gridLookup = dayActiveReservations
            .ToDictionary(r => (r.TableId!.Value, r.TimeSlot));

        IEnumerable<RestaurantTable> gridTables = area.HasValue
            ? tables.Where(t => t.Area == area.Value)
            : tables;

        List<ReservationGridRow> dayGrid = gridTables
            .Select(t => new ReservationGridRow(
                t.Id,
                t.Code,
                t.Area,
                t.Capacity,
                slots.Select(slot =>
                {
                    gridLookup.TryGetValue((t.Id, slot), out Reservation? res);
                    return new ReservationGridCell(
                        slot,
                        slot.ToString(@"hh\:mm", CultureInfo.InvariantCulture),
                        res?.Id,
                        res?.Code,
                        res?.GuestName,
                        res?.Guests ?? 0,
                        res?.Status);
                }).ToList()))
            .ToList();

        IQueryable<Reservation> query = _db.Reservations
            .AsNoTracking()
            .Include(r => r.Table)
            .Where(r => r.Date == date);

        if (area.HasValue)
        {
            query = query.Where(r => r.Area == area.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(r => r.Status == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim();
            query = query.Where(r =>
                r.Code.Contains(term) ||
                r.GuestName.Contains(term) ||
                r.Contact.Contains(term));
        }

        int totalCount = await query.CountAsync(cancellationToken);
        List<Reservation> pageRows = await query
            .OrderBy(r => r.TimeSlot)
            .ThenBy(r => r.Id)
            .Skip((safePage - 1) * safePageSize)
            .Take(safePageSize)
            .ToListAsync(cancellationToken);

        return new AdminReservationsViewModel
        {
            Date = date,
            Area = area,
            Status = status,
            Search = search,
            TimeSlots = slots.Select(s => s.ToString(@"hh\:mm", CultureInfo.InvariantCulture)).ToList(),
            DayGrid = dayGrid,
            Tables = tables.Select(t => new AdminTableChoice(t.Id, t.Code, t.Area, t.Capacity)).ToList(),
            Reservations = new PagedResult<AdminReservationRow>
            {
                Page = safePage,
                PageSize = safePageSize,
                TotalCount = totalCount,
                Items = pageRows.Select(r => new AdminReservationRow(
                    r.Id,
                    r.Code,
                    r.Date,
                    r.TimeSlot,
                    r.FormattedTimeSlot,
                    r.Guests,
                    r.Area,
                    r.TableId,
                    r.Table?.Code,
                    r.IsPrivateDining,
                    r.IsCounterTasting,
                    r.GetFormattedTastingPrice(r.Language),
                    r.GuestName,
                    r.Contact,
                    r.Occasion,
                    r.Requests,
                    r.StaffNotes,
                    r.Status,
                    r.CreatedAtUtc)).ToList()
            }
        };
    }

    /// <inheritdoc />
    public async Task<Result> UpdateStatusAsync(
        int id,
        ReservationStatus status,
        string actor,
        CancellationToken cancellationToken = default)
    {
        Reservation? reservation = await _db.Reservations.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        if (reservation is null)
        {
            return Result.NotFound("Reservation not found.");
        }

        ReservationStatus previous = reservation.Status;
        if (previous == status)
        {
            return Result.Success();
        }

        // Restoring a cancelled reservation onto a table requires checking slot conflict.
        if (previous == ReservationStatus.Cancelled && status != ReservationStatus.Cancelled && reservation.TableId.HasValue)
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
                return Result.Conflict("Cannot re-activate this reservation because the assigned table is now booked for that slot.");
            }
        }

        reservation.Status = status;
        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "ADMIN_AUDIT Actor={Actor} Action=ReservationStatusChanged EntityId={Id} Code={Code} From={From} To={To}",
            actor, reservation.Id, reservation.Code, previous, status);

        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result> ReassignTableAsync(
        int id,
        int? tableId,
        string? staffNotes,
        string actor,
        CancellationToken cancellationToken = default)
    {
        IExecutionStrategy strategy = _db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using IDbContextTransaction tx = await _db.Database.BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                cancellationToken);

            try
            {
                Reservation? reservation = await _db.Reservations
                    .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

                if (reservation is null)
                {
                    await tx.RollbackAsync(cancellationToken);
                    return Result.NotFound("Reservation not found.");
                }

                int? previousTableId = reservation.TableId;
                if (tableId.HasValue)
                {
                    RestaurantTable? targetTable = await _db.RestaurantTables
                        .AsNoTracking()
                        .FirstOrDefaultAsync(t => t.Id == tableId.Value && t.IsActive, cancellationToken);

                    if (targetTable is null)
                    {
                        await tx.RollbackAsync(cancellationToken);
                        return Result.NotFound("Target table not found or inactive.");
                    }

                    if (!reservation.IsPrivateDining && reservation.Guests > targetTable.Capacity)
                    {
                        await tx.RollbackAsync(cancellationToken);
                        return Result.Failure(
                            $"Table {targetTable.Code} seats {targetTable.Capacity}, which cannot accommodate {reservation.Guests} guests.",
                            ErrorKind.Validation);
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
                            return Result.Conflict($"Table {targetTable.Code} is already booked for {reservation.Date:yyyy-MM-dd} at {reservation.FormattedTimeSlot}.");
                        }
                    }

                    reservation.TableId = targetTable.Id;
                    reservation.Area = targetTable.Area;
                }
                else
                {
                    reservation.TableId = null;
                }

                if (staffNotes is not null)
                {
                    reservation.StaffNotes = string.IsNullOrWhiteSpace(staffNotes) ? null : staffNotes.Trim();
                }

                await _db.SaveChangesAsync(cancellationToken);
                await tx.CommitAsync(cancellationToken);

                _logger.LogInformation(
                    "ADMIN_AUDIT Actor={Actor} Action=ReservationTableReassigned EntityId={Id} Code={Code} FromTable={FromTable} ToTable={ToTable}",
                    actor, reservation.Id, reservation.Code, previousTableId, reservation.TableId);

                return Result.Success();
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException sqlEx && (sqlEx.Number == 2601 || sqlEx.Number == 2627))
            {
                await tx.RollbackAsync(cancellationToken);
                return Result.Conflict("That table is already assigned to another active reservation for the same slot.");
            }
        });
    }
}
