// File: Controllers/Api/OrdersController.cs
using System.Threading;
using System.Threading.Tasks;
using Brasa.Infrastructure.Extensions;
using Brasa.Services.Common;
using Brasa.Services.DTOs;
using Brasa.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Brasa.Controllers.Api;

/// <summary>
/// Online ordering endpoints for authoritative price quotes, checkout, and live order tracking.
/// </summary>
[Route("api/orders")]
[ApiExplorerSettings(GroupName = "Public")]
public sealed class OrdersController : BrasaApiControllerBase
{
    private readonly IOrderService _orderService;

    /// <summary>
    /// Initializes a new <see cref="OrdersController"/>.
    /// </summary>
    public OrdersController(IOrderService orderService, ILocalizationService localization)
        : base(localization)
    {
        _orderService = orderService;
    }

    /// <summary>
    /// Calculates server-side cart totals, delivery fee, free-delivery progress, and tip.
    /// </summary>
    [HttpPost("quote")]
    [EnableRateLimiting(WebApplicationBuilderExtensions.PublicPostRateLimitPolicy)]
    [ProducesResponseType(typeof(OrderQuoteResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Quote(
        [FromBody] OrderQuoteRequest request,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        FromResult(await _orderService.CalculateQuoteAsync(request, ResolveLanguage(lang), cancellationToken));

    /// <summary>
    /// Places a delivery or pickup order with immutable item/option snapshots and digital gift cards.
    /// </summary>
    [HttpPost]
    [EnableRateLimiting(WebApplicationBuilderExtensions.PublicPostRateLimitPolicy)]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Create(
        [FromBody] CreateOrderRequest request,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default)
    {
        Result<OrderDto> result = await _orderService.CreateOrderAsync(
            request,
            ResolveLanguage(lang),
            cancellationToken);

        return CreatedFromResult(result, dto => $"/api/orders/{dto.OrderNumber}/track");
    }

    /// <summary>
    /// Tracks an order's live kitchen/delivery status and timeline steps by order number (<c>BR-XXXXXX</c>).
    /// </summary>
    [HttpGet("{orderNumber}/track")]
    [HttpGet("track/{orderNumber}")]
    [EnableRateLimiting(WebApplicationBuilderExtensions.PublicPostRateLimitPolicy)]
    [ProducesResponseType(typeof(OrderTrackingDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Track(
        string orderNumber,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        FromResult(await _orderService.GetTrackingByNumberAsync(orderNumber, ResolveLanguage(lang), cancellationToken));
}
