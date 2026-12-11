// File: Controllers/Api/Admin/AdminDashboardController.cs
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Services.DTOs;
using Brasa.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Brasa.Controllers.Api.Admin;

/// <summary>
/// Admin operational analytics dashboard and real-time <c>AuditLog</c> activity feed.
/// </summary>
[Route("api/admin/dashboard")]
[ApiExplorerSettings(GroupName = "Admin")]
[Authorize(Policy = "AdminOnly")]
public sealed class AdminDashboardController : BrasaApiControllerBase
{
    private readonly IAdminDashboardApiService _dashboardService;

    /// <summary>
    /// Initializes a new <see cref="AdminDashboardController"/>.
    /// </summary>
    public AdminDashboardController(
        IAdminDashboardApiService dashboardService,
        ILocalizationService localization)
        : base(localization)
    {
        _dashboardService = dashboardService;
    }

    /// <summary>Gets today's reservation KPIs, open orders by status, revenue (USD/AZN), pending moderation counts, unread messages, and weekly subscribers.</summary>
    [HttpGet("summary")]
    [ProducesResponseType(typeof(AdminDashboardSummaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetSummary(CancellationToken cancellationToken = default) =>
        FromResult(await _dashboardService.GetSummaryAsync(cancellationToken));

    /// <summary>Gets daily reservation created, cancelled, completed, and no-show counts over the requested window (default 14 days).</summary>
    [HttpGet("reservations-trend")]
    [ProducesResponseType(typeof(IReadOnlyList<ReservationTrendPointDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetReservationsTrend(
        [FromQuery] int days = 14,
        CancellationToken cancellationToken = default) =>
        FromResult(await _dashboardService.GetReservationsTrendAsync(days, cancellationToken));

    /// <summary>Gets daily non-cancelled order counts and USD/AZN revenue totals (default 30 days).</summary>
    [HttpGet("revenue")]
    [ProducesResponseType(typeof(IReadOnlyList<RevenueTrendPointDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetRevenueTrend(
        [FromQuery] int days = 30,
        CancellationToken cancellationToken = default) =>
        FromResult(await _dashboardService.GetRevenueTrendAsync(days, cancellationToken));

    /// <summary>Gets the highest-volume ordered menu items excluding cancelled orders and gift cards.</summary>
    [HttpGet("top-dishes")]
    [ProducesResponseType(typeof(IReadOnlyList<TopDishDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetTopDishes(
        [FromQuery] int take = 10,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        FromResult(await _dashboardService.GetTopDishesAsync(take, ResolveLanguage(lang), cancellationToken));

    /// <summary>Gets monthly average guest ratings across approved non-deleted reviews.</summary>
    [HttpGet("rating-trend")]
    [ProducesResponseType(typeof(IReadOnlyList<RatingTrendPointDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetRatingTrend(CancellationToken cancellationToken = default) =>
        FromResult(await _dashboardService.GetRatingTrendAsync(cancellationToken));

    /// <summary>Gets the 20 latest operational activity events recorded in <c>AuditLogs</c>.</summary>
    [HttpGet("live")]
    [ProducesResponseType(typeof(IReadOnlyList<LiveActivityEventDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetLiveFeed(CancellationToken cancellationToken = default) =>
        FromResult(await _dashboardService.GetLiveFeedAsync(cancellationToken));
}
