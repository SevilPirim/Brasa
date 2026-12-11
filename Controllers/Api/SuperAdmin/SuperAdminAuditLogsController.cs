// File: Controllers/Api/SuperAdmin/SuperAdminAuditLogsController.cs
using System;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Services.Common;
using Brasa.Services.DTOs;
using Brasa.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Brasa.Controllers.Api.SuperAdmin;

/// <summary>
/// SuperAdmin security and operational audit log explorer and CSV export endpoints (<c>/api/superadmin/audit-logs</c>).
/// </summary>
[Route("api/superadmin/audit-logs")]
[ApiExplorerSettings(GroupName = "SuperAdmin")]
[Authorize(Policy = "SuperAdminOnly")]
public sealed class SuperAdminAuditLogsController : BrasaApiControllerBase
{
    private readonly ISuperAdminAuditLogService _auditLogService;

    /// <summary>
    /// Initializes a new <see cref="SuperAdminAuditLogsController"/>.
    /// </summary>
    public SuperAdminAuditLogsController(
        ISuperAdminAuditLogService auditLogService,
        ILocalizationService localization)
        : base(localization)
    {
        _auditLogService = auditLogService;
    }

    /// <summary>Lists paginated audit log records filtered by user, action, target entity, and date range.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<AuditLogItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> List(
        [FromQuery] AuditLogFilterQuery query,
        CancellationToken cancellationToken = default) =>
        FromResult(await _auditLogService.QueryAsync(query, cancellationToken));

    /// <summary>Exports filtered audit log records as a formula-safe UTF-8 BOM CSV spreadsheet file.</summary>
    [HttpGet("export")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ExportCsv(
        [FromQuery] AuditLogFilterQuery query,
        CancellationToken cancellationToken = default)
    {
        byte[] csvBytes = await _auditLogService.ExportCsvAsync(query, cancellationToken);
        string fileName = $"brasa-audit-logs-{DateTime.UtcNow:yyyyMMdd-HHmm}.csv";
        return File(csvBytes, "text/csv; charset=utf-8", fileName);
    }
}
