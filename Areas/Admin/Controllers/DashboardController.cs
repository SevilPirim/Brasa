// File: Areas/Admin/Controllers/DashboardController.cs
using System.Threading;
using System.Threading.Tasks;
using Brasa.Areas.Admin.Models;
using Brasa.Areas.Admin.Services;
using Microsoft.AspNetCore.Mvc;

namespace Brasa.Areas.Admin.Controllers;

/// <summary>
/// Admin dashboard showing today's reservations, open orders, pending reviews, and unread messages.
/// </summary>
public sealed class DashboardController : AdminControllerBase
{
    private readonly IAdminDashboardService _dashboardService;

    /// <summary>
    /// Initializes a new <see cref="DashboardController"/>.
    /// </summary>
    public DashboardController(IAdminDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    /// <summary>
    /// Displays the live operational dashboard.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken = default)
    {
        DashboardViewModel model = await _dashboardService.GetDashboardAsync(cancellationToken);
        return View(model);
    }
}
