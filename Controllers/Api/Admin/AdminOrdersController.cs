// File: Controllers/Api/Admin/AdminOrdersController.cs
using System.Threading;
using System.Threading.Tasks;
using Brasa.Domain.Enums;
using Brasa.Services.DTOs;
using Brasa.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Brasa.Controllers.Api.Admin;

/// <summary>
/// Admin kitchen order board, workflow advancement, cancellation, and printable kitchen ticket endpoints.
/// </summary>
[Route("api/admin/orders")]
[ApiExplorerSettings(GroupName = "Admin")]
[Authorize(Policy = "AdminOnly")]
public sealed class AdminOrdersController : BrasaApiControllerBase
{
    private readonly IAdminOrdersApiService _ordersService;

    /// <summary>
    /// Initializes a new <see cref="AdminOrdersController"/>.
    /// </summary>
    public AdminOrdersController(
        IAdminOrdersApiService ordersService,
        ILocalizationService localization)
        : base(localization)
    {
        _ordersService = ordersService;
    }

    /// <summary>Gets live orders grouped by kitchen status alongside a filtered, paginated order ledger.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(AdminOrdersBoardApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetBoard(
        [FromQuery] OrderStatus? status = null,
        [FromQuery] OrderType? orderType = null,
        [FromQuery] string? search = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        FromResult(await _ordersService.GetBoardAsync(
            status,
            orderType,
            search,
            page,
            pageSize,
            ResolveLanguage(lang),
            cancellationToken));

    /// <summary>Gets complete order details, options, and tracking timeline steps by order ID.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(OrderTrackingDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        int id,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        FromResult(await _ordersService.GetByIdAsync(id, ResolveLanguage(lang), cancellationToken));

    /// <summary>Advances the order to the next status along its Delivery or Pickup lifecycle flow.</summary>
    [HttpPost("{id:int}/advance")]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Advance(
        int id,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        FromResult(await _ordersService.AdvanceStatusAsync(id, ResolveLanguage(lang), cancellationToken));

    /// <summary>Cancels a non-terminal order with an optional cancellation reason.</summary>
    [HttpPost("{id:int}/cancel")]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Cancel(
        int id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] AdminCancelReasonRequest? request = null,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        FromResult(await _ordersService.CancelOrderAsync(
            id,
            request ?? new AdminCancelReasonRequest(),
            ResolveLanguage(lang),
            cancellationToken));

    /// <summary>Returns a printable bilingual JSON kitchen ticket projection for POS/thermal rendering.</summary>
    [HttpGet("{id:int}/ticket")]
    [ProducesResponseType(typeof(AdminOrderTicketDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetTicket(
        int id,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        FromResult(await _ordersService.GetTicketAsync(id, ResolveLanguage(lang), cancellationToken));
}
