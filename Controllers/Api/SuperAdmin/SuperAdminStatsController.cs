// File: Controllers/Api/SuperAdmin/SuperAdminStatsController.cs
using System;
using System.Text.Json;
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
/// SuperAdmin lifetime platform overview and JSON/CSV export endpoints (<c>/api/superadmin/stats/**</c>).
/// </summary>
[Route("api/superadmin/stats")]
[ApiExplorerSettings(GroupName = "SuperAdmin")]
[Authorize(Policy = "SuperAdminOnly")]
public sealed class SuperAdminStatsController : BrasaApiControllerBase
{
    private static readonly JsonSerializerOptions JsonExportOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    private readonly ISuperAdminStatsService _statsService;

    /// <summary>
    /// Initializes a new <see cref="SuperAdminStatsController"/>.
    /// </summary>
    public SuperAdminStatsController(
        ISuperAdminStatsService statsService,
        ILocalizationService localization)
        : base(localization)
    {
        _statsService = statsService;
    }

    /// <summary>Gets lifetime platform revenue (USD/AZN), orders, reservations, customers, admins, and approved rating stats.</summary>
    [HttpGet("overview")]
    [ProducesResponseType(typeof(SuperAdminGlobalStatsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetOverview(CancellationToken cancellationToken = default) =>
        FromResult(await _statsService.GetOverviewAsync(cancellationToken));

    /// <summary>Exports lifetime global platform statistics as CSV (default) or formatted JSON.</summary>
    [HttpGet("export")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Export(
        [FromQuery] string format = "csv",
        CancellationToken cancellationToken = default)
    {
        string normalized = string.IsNullOrWhiteSpace(format) ? "csv" : format.Trim().ToLowerInvariant();
        string stamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmm");

        if (normalized == "csv")
        {
            byte[] csvBytes = await _statsService.ExportCsvAsync(cancellationToken);
            return File(csvBytes, "text/csv; charset=utf-8", $"brasa-global-stats-{stamp}.csv");
        }

        if (normalized == "json")
        {
            Result<SuperAdminGlobalStatsDto> overview = await _statsService.GetOverviewAsync(cancellationToken);
            if (!overview.IsSuccess)
            {
                return FromResult(overview);
            }

            byte[] jsonBytes = JsonSerializer.SerializeToUtf8Bytes(overview.Value, JsonExportOptions);
            return File(jsonBytes, "application/json; charset=utf-8", $"brasa-global-stats-{stamp}.json");
        }

        ModelState.AddModelError(nameof(format), "Format must be 'csv' or 'json'.");
        return ValidationProblem(ModelState);
    }
}
