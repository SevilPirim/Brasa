// File: Controllers/Api/AuthController.cs
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Services.Common;
using Brasa.Services.DTOs;
using Brasa.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WebInfra = Brasa.Infrastructure.Extensions.WebApplicationBuilderExtensions;

namespace Brasa.Controllers.Api;

/// <summary>
/// Authentication, token rotation, password lifecycle, and caller profile endpoints (<c>/api/auth</c>).
/// </summary>
[Route("api/auth")]
[ApiExplorerSettings(GroupName = "Auth")]
public sealed class AuthController : BrasaApiControllerBase
{
    private readonly IAuthService _authService;
    private readonly ICurrentUser _currentUser;

    /// <summary>
    /// Initializes a new <see cref="AuthController"/>.
    /// </summary>
    public AuthController(
        IAuthService authService,
        ICurrentUser currentUser,
        ILocalizationService localization)
        : base(localization)
    {
        _authService = authService;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Registers a new Customer account, creates a 1:1 customer profile, merges any anonymous cart matching
    /// <c>X-Cart-Token</c>, and issues JWT access and refresh tokens.
    /// </summary>
    [HttpPost("register")]
    [AllowAnonymous]
    [EnableRateLimiting(WebInfra.AuthRateLimitPolicy)]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status423Locked)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Register(
        [FromBody] RegisterRequest request,
        [FromHeader(Name = "X-Cart-Token")] string? cartToken = null,
        CancellationToken cancellationToken = default)
    {
        if (!TryParseGuestCartToken(cartToken, out Guid? parsedCartToken, out IActionResult? headerError))
        {
            return headerError!;
        }

        Result<AuthResponse> result = await _authService.RegisterAsync(
            request,
            parsedCartToken,
            ResolveClientKey(),
            Localization.GetCurrentLanguage(),
            cancellationToken);

        return FromResult(result);
    }

    /// <summary>
    /// Authenticates with email (or staff username) and password, enforces 5-failure lockout,
    /// merges any anonymous cart matching <c>X-Cart-Token</c>, and issues JWT access and refresh tokens.
    /// </summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(WebInfra.AuthRateLimitPolicy)]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status423Locked)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest request,
        [FromHeader(Name = "X-Cart-Token")] string? cartToken = null,
        CancellationToken cancellationToken = default)
    {
        if (!TryParseGuestCartToken(cartToken, out Guid? parsedCartToken, out IActionResult? headerError))
        {
            return headerError!;
        }

        Result<AuthResponse> result = await _authService.LoginAsync(
            request,
            parsedCartToken,
            ResolveClientKey(),
            cancellationToken);

        return FromResult(result);
    }

    /// <summary>
    /// Rotates a valid refresh token into a new access and refresh token pair.
    /// Reusing a previously revoked refresh token immediately revokes all active sessions for security.
    /// </summary>
    [HttpPost("refresh")]
    [AllowAnonymous]
    [EnableRateLimiting(WebInfra.AuthRateLimitPolicy)]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status423Locked)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Refresh(
        [FromBody] RefreshRequest request,
        CancellationToken cancellationToken = default)
    {
        Result<AuthResponse> result = await _authService.RefreshAsync(
            request,
            ResolveClientKey(),
            cancellationToken);

        return FromResult(result);
    }

    /// <summary>
    /// Revokes the supplied refresh token, or all active refresh tokens for the signed-in caller when omitted.
    /// </summary>
    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status423Locked)]
    public async Task<IActionResult> Logout(
        [FromBody] LogoutRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        if (_currentUser.UserId is not int userId)
        {
            return Unauthorized();
        }

        Result result = await _authService.LogoutAsync(userId, request?.RefreshToken, cancellationToken);
        return FromResult(result);
    }

    /// <summary>
    /// Changes the authenticated caller's password and revokes active refresh token sessions.
    /// </summary>
    [HttpPost("change-password")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status423Locked)]
    public async Task<IActionResult> ChangePassword(
        [FromBody] ChangePasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        if (_currentUser.UserId is not int userId)
        {
            return Unauthorized();
        }

        Result result = await _authService.ChangePasswordAsync(userId, request, cancellationToken);
        return FromResult(result);
    }

    /// <summary>
    /// Returns the authenticated caller's account details and 1:1 customer profile summary.
    /// </summary>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(MeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status423Locked)]
    public async Task<IActionResult> GetMe(CancellationToken cancellationToken = default)
    {
        if (_currentUser.UserId is not int userId)
        {
            return Unauthorized();
        }

        Result<MeResponse> result = await _authService.GetMeAsync(userId, cancellationToken);
        return FromResult(result);
    }

    /// <summary>
    /// Updates the authenticated caller's name, language, phone, marketing opt-in, notes, and avatar URL.
    /// </summary>
    [HttpPut("me")]
    [Authorize]
    [ProducesResponseType(typeof(MeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status423Locked)]
    public async Task<IActionResult> UpdateMe(
        [FromBody] UpdateMeRequest request,
        CancellationToken cancellationToken = default)
    {
        if (_currentUser.UserId is not int userId)
        {
            return Unauthorized();
        }

        Result<MeResponse> result = await _authService.UpdateMeAsync(userId, request, cancellationToken);
        return FromResult(result);
    }

    private bool TryParseGuestCartToken(
        string? rawHeader,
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
            Brasa.Domain.Enums.Language effectiveLang = Localization.GetCurrentLanguage();
            errorResult = FromResult(
                Result<AuthResponse>.ValidationFailure(
                    new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["X-Cart-Token"] = new[]
                        {
                            Brasa.Domain.Entities.LocalizedText.Pick(
                                "X-Cart-Token header must be a valid non-empty GUID.",
                                "X-Cart-Token başlığı etibarlı və boş olmayan GUID olmalıdır.",
                                effectiveLang)
                        }
                    },
                    Brasa.Domain.Entities.LocalizedText.Pick(
                        "Invalid guest cart token header.",
                        "Yanlış qonaq səbət nişanı başlığı.",
                        effectiveLang)));
            return false;
        }

        parsedToken = guid;
        return true;
    }
}
