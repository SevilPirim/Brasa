// File: Services/Implementations/SuperAdminAuditLogService.cs
using System;
using System.Collections.Generic;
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
using Microsoft.EntityFrameworkCore;

namespace Brasa.Services.Implementations;

/// <summary>
/// SuperAdmin security audit log query and UTF-8 BOM formula-safe CSV export service.
/// </summary>
public sealed class SuperAdminAuditLogService : ISuperAdminAuditLogService
{
    private const int MaxCsvExportRows = 10000;

    private readonly BrasaDbContext _db;
    private readonly IAuditService _auditService;
    private readonly ILocalizationService _localization;

    /// <summary>
    /// Initializes a new <see cref="SuperAdminAuditLogService"/>.
    /// </summary>
    public SuperAdminAuditLogService(
        BrasaDbContext db,
        IAuditService auditService,
        ILocalizationService localization)
    {
        _db = db;
        _auditService = auditService;
        _localization = localization;
    }

    /// <inheritdoc />
    public async Task<Result<PagedResult<AuditLogItemDto>>> QueryAsync(
        AuditLogFilterQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (query.DateFrom.HasValue && query.DateTo.HasValue)
        {
            DateTime fromUtc = DateTime.SpecifyKind(query.DateFrom.Value, DateTimeKind.Utc);
            DateTime toBoundUtc = query.DateTo.Value.TimeOfDay == TimeSpan.Zero
                ? DateTime.SpecifyKind(query.DateTo.Value.Date.AddDays(1), DateTimeKind.Utc).AddTicks(-1)
                : DateTime.SpecifyKind(query.DateTo.Value, DateTimeKind.Utc);

            if (fromUtc > toBoundUtc)
            {
                Language language = _localization.GetCurrentLanguage();
                return Result<PagedResult<AuditLogItemDto>>.ValidationFailure(
                    new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                    {
                        [nameof(query.DateFrom)] = new[]
                        {
                            LocalizedText.Pick(
                                "DateFrom cannot be later than DateTo.",
                                "Başlanğıc tarixi son tarixdən böyük ola bilməz.",
                                language)
                        }
                    },
                    LocalizedText.Pick(
                        "Invalid audit log date range.",
                        "Yanlış audit jurnalı tarix aralığı.",
                        language));
            }
        }

        IQueryable<AuditLog> filtered = BuildFilteredQuery(query)
            .OrderByDescending(a => a.CreatedAtUtc)
            .ThenByDescending(a => a.Id);

        PagedResult<AuditLogItemDto> paged = await filtered.ToPagedResultAsync(
            query.Page,
            query.PageSize,
            MapAuditItem,
            maxPageSize: 100,
            cancellationToken: cancellationToken);

        return Result<PagedResult<AuditLogItemDto>>.Success(paged);
    }

    /// <inheritdoc />
    public async Task<byte[]> ExportCsvAsync(
        AuditLogFilterQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        List<AuditLog> rows = await BuildFilteredQuery(query)
            .OrderByDescending(a => a.CreatedAtUtc)
            .ThenByDescending(a => a.Id)
            .Take(MaxCsvExportRows)
            .ToListAsync(cancellationToken);

        string[] headers =
        {
            "Id",
            "CreatedAtUtc",
            "UserId",
            "UserName",
            "Role",
            "Action",
            "EntityName",
            "EntityId",
            "Ip",
            "DetailsJson"
        };

        IEnumerable<IReadOnlyList<string?>> csvRows = rows.Select(a => new string?[]
        {
            a.Id.ToString(CultureInfo.InvariantCulture),
            a.CreatedAtUtc.ToString("O", CultureInfo.InvariantCulture),
            a.UserId?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
            a.UserName,
            a.Role,
            a.Action,
            a.EntityName,
            a.EntityId ?? string.Empty,
            a.Ip ?? string.Empty,
            a.DetailsJson
        });

        await _auditService.LogAsync(
            "SuperAdminAuditLogsExported",
            nameof(AuditLog),
            null,
            new { exportedCount = rows.Count, query.Action, query.Entity, query.User, query.UserId },
            saveChanges: true,
            cancellationToken);

        return CsvExportHelper.BuildUtf8BomCsv(headers, csvRows);
    }

    private IQueryable<AuditLog> BuildFilteredQuery(AuditLogFilterQuery query)
    {
        IQueryable<AuditLog> q = _db.AuditLogs.AsNoTracking();

        if (query.UserId.HasValue)
        {
            q = q.Where(a => a.UserId == query.UserId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.User))
        {
            string term = query.User.Trim();
            q = q.Where(a => a.UserName.Contains(term) || a.Role.Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(query.Action))
        {
            string actionTerm = query.Action.Trim();
            q = q.Where(a => a.Action.Contains(actionTerm));
        }

        if (!string.IsNullOrWhiteSpace(query.Entity))
        {
            string entityTerm = query.Entity.Trim();
            q = q.Where(a =>
                a.EntityName.Contains(entityTerm) ||
                (a.EntityId != null && a.EntityId.Contains(entityTerm)));
        }

        if (query.DateFrom.HasValue)
        {
            DateTime fromUtc = DateTime.SpecifyKind(query.DateFrom.Value, DateTimeKind.Utc);
            q = q.Where(a => a.CreatedAtUtc >= fromUtc);
        }

        if (query.DateTo.HasValue)
        {
            DateTime rawTo = query.DateTo.Value;
            if (rawTo.TimeOfDay == TimeSpan.Zero)
            {
                DateTime exclusiveEndUtc = DateTime.SpecifyKind(rawTo.Date.AddDays(1), DateTimeKind.Utc);
                q = q.Where(a => a.CreatedAtUtc < exclusiveEndUtc);
            }
            else
            {
                DateTime inclusiveEndUtc = DateTime.SpecifyKind(rawTo, DateTimeKind.Utc);
                q = q.Where(a => a.CreatedAtUtc <= inclusiveEndUtc);
            }
        }

        return q;
    }

    private static AuditLogItemDto MapAuditItem(AuditLog a) =>
        new(
            a.Id,
            a.UserId,
            a.UserName,
            a.Role,
            a.Action,
            a.EntityName,
            a.EntityId,
            a.DetailsJson,
            a.Ip,
            a.CreatedAtUtc);
}
