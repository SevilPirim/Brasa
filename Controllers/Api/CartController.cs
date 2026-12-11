// File: Controllers/Api/CartController.cs
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Domain.Entities;
using Brasa.Domain.Enums;
using Brasa.Services.Common;
using Brasa.Services.DTOs;
using Brasa.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WebInfra = Brasa.Infrastructure.Extensions.WebApplicationBuilderExtensions;

namespace Brasa.Controllers.Api;

file sealed class CustomerOrGuestOnlyAttribute : Microsoft.AspNetCore.Mvc.Filters.ActionFilterAttribute
{
    public override void OnActionExecuting(Microsoft.AspNetCore.Mvc.Filters.ActionExecutingContext context)
    {
        System.Security.Claims.ClaimsPrincipal user = context.HttpContext.User;
        if (user.Identity?.IsAuthenticated == true &&
            !user.IsInRole(Brasa.Domain.Enums.UserRoleNames.Customer))
        {
            context.Result = new ForbidResult();
        }
    }
}

/// <summary>
/// Server-authoritative shopping cart and checkout endpoints (<c>/api/cart</c>).
/// Works both for authenticated customers (Bearer JWT) and anonymous guests (via <c>X-Cart-Token</c> header).
/// </summary>
[Route("api/cart")]
[ApiExplorerSettings(GroupName = "Customer")]
[AllowAnonymous]
[CustomerOrGuestOnly]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
public sealed class CartController : BrasaApiControllerBase
{
    private const string CartTokenHeaderName = "X-Cart-Token";

    private readonly ICartService _cartService;
    private readonly ICurrentUser _currentUser;

    /// <summary>
    /// Initializes a new <see cref="CartController"/>.
    /// </summary>
    public CartController(
        ICartService cartService,
        ICurrentUser currentUser,
        ILocalizationService localization)
        : base(localization)
    {
        _cartService = cartService;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Retrieves the active shopping cart recalculated server-side.
    /// Anonymous callers receive a new <c>X-Cart-Token</c> response header if none was supplied.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(CartResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetCart(
        [FromHeader(Name = CartTokenHeaderName)] string? cartToken = null,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default)
    {
        Language effectiveLang = ResolveLanguage(lang);
        if (!TryParseGuestToken(cartToken, effectiveLang, out Guid? parsedToken, out IActionResult? error))
        {
            return error!;
        }

        return FromCartResult(await _cartService.GetCartAsync(
            _currentUser.UserId,
            parsedToken,
            effectiveLang,
            cancellationToken));
    }

    /// <summary>
    /// Adds a menu dish to the cart (merging identical dish + options + note) after validating availability,
    /// mandatory doneness for meat dishes, optional side, and add-on applicability.
    /// </summary>
    [HttpPost("items")]
    [ProducesResponseType(typeof(CartResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddItem(
        [FromBody] AddCartItemRequest request,
        [FromHeader(Name = CartTokenHeaderName)] string? cartToken = null,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default)
    {
        Language effectiveLang = ResolveLanguage(lang);
        if (!TryParseGuestToken(cartToken, effectiveLang, out Guid? parsedToken, out IActionResult? error))
        {
            return error!;
        }

        return FromCartResult(await _cartService.AddItemAsync(
            _currentUser.UserId,
            parsedToken,
            request,
            effectiveLang,
            cancellationToken));
    }

    /// <summary>
    /// Updates quantity, kitchen note, and options on an existing cart line.
    /// </summary>
    [HttpPut("items/{id:int}")]
    [ProducesResponseType(typeof(CartResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateItem(
        int id,
        [FromBody] UpdateCartItemRequest request,
        [FromHeader(Name = CartTokenHeaderName)] string? cartToken = null,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default)
    {
        Language effectiveLang = ResolveLanguage(lang);
        if (!TryParseGuestToken(cartToken, effectiveLang, out Guid? parsedToken, out IActionResult? error))
        {
            return error!;
        }

        return FromCartResult(await _cartService.UpdateItemAsync(
            _currentUser.UserId,
            parsedToken,
            id,
            request,
            effectiveLang,
            cancellationToken));
    }

    /// <summary>
    /// Removes a line item from the active cart and returns updated totals.
    /// </summary>
    [HttpDelete("items/{id:int}")]
    [ProducesResponseType(typeof(CartResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveItem(
        int id,
        [FromHeader(Name = CartTokenHeaderName)] string? cartToken = null,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default)
    {
        Language effectiveLang = ResolveLanguage(lang);
        if (!TryParseGuestToken(cartToken, effectiveLang, out Guid? parsedToken, out IActionResult? error))
        {
            return error!;
        }

        return FromCartResult(await _cartService.RemoveItemAsync(
            _currentUser.UserId,
            parsedToken,
            id,
            effectiveLang,
            cancellationToken));
    }

    /// <summary>
    /// Clears all items from the active shopping cart while preserving delivery/tip options.
    /// </summary>
    [HttpDelete]
    [ProducesResponseType(typeof(CartResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Clear(
        [FromHeader(Name = CartTokenHeaderName)] string? cartToken = null,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default)
    {
        Language effectiveLang = ResolveLanguage(lang);
        if (!TryParseGuestToken(cartToken, effectiveLang, out Guid? parsedToken, out IActionResult? error))
        {
            return error!;
        }

        return FromCartResult(await _cartService.ClearAsync(
            _currentUser.UserId,
            parsedToken,
            effectiveLang,
            cancellationToken));
    }

    /// <summary>
    /// Sets fulfillment type (<c>Delivery</c>/<c>Pickup</c>) and gratuity preset (<c>0</c>, <c>10</c>, <c>15</c>) on the active cart.
    /// </summary>
    [HttpPut("options")]
    [ProducesResponseType(typeof(CartResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SetOptions(
        [FromBody] SetCartOptionsRequest request,
        [FromHeader(Name = CartTokenHeaderName)] string? cartToken = null,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default)
    {
        Language effectiveLang = ResolveLanguage(lang);
        if (!TryParseGuestToken(cartToken, effectiveLang, out Guid? parsedToken, out IActionResult? error))
        {
            return error!;
        }

        return FromCartResult(await _cartService.SetOptionsAsync(
            _currentUser.UserId,
            parsedToken,
            request,
            effectiveLang,
            cancellationToken));
    }

    /// <summary>
    /// Adds a digital gift card line to the active cart (default $50 / 85 ₼ or custom amount).
    /// </summary>
    [HttpPost("gift-card")]
    [ProducesResponseType(typeof(CartResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> AddGiftCard(
        [FromBody] AddGiftCardRequest request,
        [FromHeader(Name = CartTokenHeaderName)] string? cartToken = null,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default)
    {
        Language effectiveLang = ResolveLanguage(lang);
        if (!TryParseGuestToken(cartToken, effectiveLang, out Guid? parsedToken, out IActionResult? error))
        {
            return error!;
        }

        return FromCartResult(await _cartService.AddGiftCardAsync(
            _currentUser.UserId,
            parsedToken,
            request,
            effectiveLang,
            cancellationToken));
    }

    /// <summary>
    /// Converts the active cart into a persisted order inside a single database transaction.
    /// Authenticated customers may supply a saved <c>addressId</c>; anonymous guests must sign in to use
    /// saved addresses or may check out directly as guests with an inline <c>address</c> and <c>phone</c>.
    /// </summary>
    [HttpPost("checkout")]
    [EnableRateLimiting(WebInfra.CheckoutRateLimitPolicy)]
    [ProducesResponseType(typeof(CheckoutResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Checkout(
        [FromBody] CheckoutRequest request,
        [FromHeader(Name = CartTokenHeaderName)] string? cartToken = null,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default)
    {
        Language effectiveLang = ResolveLanguage(lang);
        if (!TryParseGuestToken(cartToken, effectiveLang, out Guid? parsedToken, out IActionResult? error))
        {
            return error!;
        }

        Result<CheckoutResponse> result = await _cartService.CheckoutAsync(
            _currentUser.UserId,
            parsedToken,
            request,
            effectiveLang,
            ResolveClientKey(),
            cancellationToken);

        return FromResult(result);
    }

    private IActionResult FromCartResult(Result<CartOperationResult> result)
    {
        if (result.IsSuccess && result.Value is not null)
        {
            if (!_currentUser.IsAuthenticated &&
                result.Value.GuestCartToken is Guid guestToken &&
                guestToken != Guid.Empty)
            {
                Response.Headers[CartTokenHeaderName] = guestToken.ToString();
            }

            return Ok(result.Value.Cart);
        }

        return FromResult(result);
    }

    private bool TryParseGuestToken(
        string? rawHeader,
        Language language,
        out Guid? parsedToken,
        out IActionResult? errorResult)
    {
        parsedToken = null;
        errorResult = null;

        if (string.IsNullOrWhiteSpace(rawHeader))
        {
            return true;
        }

        if (!Guid.TryParse(rawHeader.Trim(), out Guid guid) || guid == Guid.Empty)
        {
            errorResult = FromResult(
                Result<CartResponse>.ValidationFailure(
                    new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                    {
                        [CartTokenHeaderName] = new[]
                        {
                            LocalizedText.Pick(
                                "X-Cart-Token header must be a valid non-empty GUID.",
                                "X-Cart-Token başlığı etibarlı GUID formatında olmalıdır.",
                                language)
                        }
                    },
                    LocalizedText.Pick(
                        "Invalid guest cart token header.",
                        "Səbət token başlığı etibarsızdır.",
                        language)));
            return false;
        }

        parsedToken = guid;
        return true;
    }
}
