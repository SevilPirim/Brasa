// File: Areas/Admin/Controllers/OrdersController.cs
using System.Threading;
using System.Threading.Tasks;
using Brasa.Areas.Admin.Models;
using Brasa.Areas.Admin.Services;
using Brasa.Domain.Enums;
using Brasa.Services.Common;
using Brasa.Services.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace Brasa.Areas.Admin.Controllers;

/// <summary>
/// Admin controller for live kitchen/delivery order progression, cancellation, and ticket printing.
/// </summary>
public sealed class OrdersController : AdminControllerBase
{
    private readonly IAdminOrderService _orderService;

    /// <summary>
    /// Initializes a new <see cref="OrdersController"/>.
    /// </summary>
    public OrdersController(IAdminOrderService orderService)
    {
        _orderService = orderService;
    }

    /// <summary>
    /// Displays the live order board grouped by status and paginated order history.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Index(
        [FromQuery] OrderStatus? status = null,
        [FromQuery] OrderType? orderType = null,
        [FromQuery] string? search = null,
        [FromQuery] int page = 1,
        CancellationToken cancellationToken = default)
    {
        AdminOrdersViewModel model = await _orderService.GetOrdersAsync(status, orderType, search, page, 15, cancellationToken);
        return View(model);
    }

    /// <summary>
    /// Advances an active order to its next fulfillment step.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AdvanceStatus(
        int id,
        OrderStatus? status = null,
        OrderType? orderType = null,
        string? search = null,
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        Result<OrderStatus> result = await _orderService.AdvanceStatusAsync(id, ActorName, cancellationToken);
        if (result.IsFailure)
        {
            SetErrorFlash(result.ErrorMessage ?? Pick("Sifariş statusunu irəli çəkmək mümkün olmadı.", "Could not advance order status."));
        }
        else
        {
            SetSuccessFlash(Pick(
                $"Sifariş «{AdminL10n.T(result.Value, true)}» mərhələsinə keçirildi.",
                $"Order advanced to {result.Value}."));
        }

        return RedirectToAction(nameof(Index), new { status, orderType, search, page });
    }

    /// <summary>
    /// Cancels an active order with an optional staff reason.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(
        int id,
        string? reason = null,
        OrderStatus? status = null,
        OrderType? orderType = null,
        string? search = null,
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        Result result = await _orderService.CancelOrderAsync(id, reason, ActorName, cancellationToken);
        if (result.IsFailure)
        {
            SetErrorFlash(result.ErrorMessage ?? Pick("Sifarişi ləğv etmək mümkün olmadı.", "Could not cancel order."));
        }
        else
        {
            SetSuccessFlash(Pick("Sifariş ləğv edildi.", "Order cancelled."));
        }

        return RedirectToAction(nameof(Index), new { status, orderType, search, page });
    }

    /// <summary>
    /// Renders a clean printable kitchen/courier ticket for an order.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> PrintTicket(int id, CancellationToken cancellationToken = default)
    {
        Result<OrderDto> result = await _orderService.GetOrderTicketAsync(id, cancellationToken);
        if (result.IsFailure || result.Value is null)
        {
            SetErrorFlash(result.ErrorMessage ?? Pick("Sifariş tapılmadı.", "Order not found."));
            return RedirectToAction(nameof(Index));
        }

        return View(result.Value);
    }
}
