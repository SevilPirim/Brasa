// File: Areas/Admin/Controllers/AuthController.cs
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Areas.Admin.Models;
using Brasa.Areas.Admin.Services;
using Brasa.Domain.Entities;
using Brasa.Infrastructure.Extensions;
using Brasa.Services.Common;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Brasa.Areas.Admin.Controllers;

/// <summary>
/// Cookie authentication controller for the BRASA administration area.
/// </summary>
[Area("Admin")]
[ApiExplorerSettings(IgnoreApi = true)]
public sealed class AuthController : Controller
{
    private readonly IAdminAuthService _authService;

    /// <summary>
    /// Initializes a new <see cref="AuthController"/>.
    /// </summary>
    public AuthController(IAdminAuthService authService)
    {
        _authService = authService;
    }

    /// <summary>
    /// Displays the administrator sign-in form.
    /// </summary>
    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login([FromQuery] string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToSafeTarget(returnUrl);
        }

        return View(new AdminLoginViewModel { ReturnUrl = returnUrl });
    }

    /// <summary>
    /// Verifies credentials with PBKDF2 + 5-failure lockout and issues an encrypted auth cookie.
    /// </summary>
    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting(WebApplicationBuilderExtensions.AuthRateLimitPolicy)]
    public async Task<IActionResult> Login(
        AdminLoginViewModel model,
        CancellationToken cancellationToken = default)
    {
        bool isAz = AdminL10n.IsAz(HttpContext);
        if (!ModelState.IsValid)
        {
            if (isAz)
            {
                if (string.IsNullOrWhiteSpace(model.Username))
                {
                    ModelState.Remove(nameof(model.Username));
                    ModelState.AddModelError(nameof(model.Username), "İstifadəçi adı tələb olunur.");
                }

                if (string.IsNullOrWhiteSpace(model.Password))
                {
                    ModelState.Remove(nameof(model.Password));
                    ModelState.AddModelError(nameof(model.Password), "Parol tələb olunur.");
                }
            }

            return View(model);
        }

        string? clientIp = HttpContext.Connection.RemoteIpAddress?.ToString();
        Result<ApplicationUser> authResult = await _authService.AuthenticateAsync(
            model.Username,
            model.Password,
            clientIp,
            cancellationToken);

        if (authResult.IsFailure || authResult.Value is null)
        {
            string localizedError = authResult.ErrorCode switch
            {
                "ADMIN_LOCKED_OUT" => AdminL10n.Pick(
                    isAz,
                    "Çox sayda uğursuz giriş cəhdi. Hesab 15 dəqiqəlik müvəqqəti bloklanıb.",
                    authResult.ErrorMessage ?? "Too many failed login attempts. Account is temporarily locked for 15 minutes."),
                "ADMIN_ROLE_REQUIRED" => AdminL10n.Pick(
                    isAz,
                    "Giriş yalnız səlahiyyətli BRASA heyəti üçündür.",
                    authResult.ErrorMessage ?? "Access is restricted to authorized BRASA staff."),
                "INVALID_CREDENTIALS" => AdminL10n.Pick(
                    isAz,
                    "Yanlış istifadəçi adı və ya parol.",
                    authResult.ErrorMessage ?? "Invalid username or password."),
                _ => AdminL10n.Pick(
                    isAz,
                    "Giriş cəhdi uğursuz oldu.",
                    authResult.ErrorMessage ?? "Invalid login attempt.")
            };

            ModelState.AddModelError(string.Empty, localizedError);
            return View(model);
        }

        ClaimsPrincipal principal = await _authService.CreatePrincipalAsync(authResult.Value);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties
            {
                IsPersistent = model.RememberMe,
                AllowRefresh = true
            });

        return RedirectToSafeTarget(model.ReturnUrl);
    }

    /// <summary>
    /// Sets the preferred Admin UI language cookie (<c>"az"</c> or <c>"en"</c>) and redirects back safely.
    /// </summary>
    [HttpGet]
    [AllowAnonymous]
    public IActionResult SetLanguage([FromQuery] string lang = "az", [FromQuery] string? returnUrl = null)
    {
        string normalized = string.Equals(lang, "en", System.StringComparison.OrdinalIgnoreCase) ? "en" : "az";
        Response.Cookies.Append(
            AdminL10n.CookieName,
            normalized,
            new CookieOptions
            {
                HttpOnly = false,
                SameSite = SameSiteMode.Lax,
                IsEssential = true,
                Expires = System.DateTimeOffset.UtcNow.AddDays(180),
                Path = "/"
            });

        return RedirectToSafeTarget(returnUrl);
    }

    /// <summary>
    /// Signs out the current administrator and clears the authentication cookie.
    /// </summary>
    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        bool isAz = AdminL10n.IsAz(HttpContext);
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData[AdminControllerBase.SuccessFlashKey] = AdminL10n.Pick(
            isAz,
            "Hesabdan təhlükəsiz şəkildə çıxdınız.",
            "You have been signed out cleanly.");
        return RedirectToAction(nameof(Login));
    }

    private IActionResult RedirectToSafeTarget(string? returnUrl)
    {
        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
    }
}
