// File: Areas/Admin/Services/AdminAuthService.cs
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Domain.Entities;
using Brasa.Domain.Enums;
using Brasa.Services.Common;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using IdentitySignInResult = Microsoft.AspNetCore.Identity.SignInResult;

namespace Brasa.Areas.Admin.Services;

/// <summary>
/// Authenticates administrators against ASP.NET Core Identity with 5-failure / 15-minute lockout enforcement.
/// </summary>
public sealed class AdminAuthService : IAdminAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<AdminAuthService> _logger;

    /// <summary>
    /// Initializes a new <see cref="AdminAuthService"/>.
    /// </summary>
    public AdminAuthService(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        TimeProvider timeProvider,
        ILogger<AdminAuthService> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<Result<ApplicationUser>> AuthenticateAsync(
        string username,
        string password,
        string? clientIp,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            return Result<ApplicationUser>.ValidationFailure("Username", "Username and password are required.");
        }

        string lookup = username.Trim();
        ApplicationUser? user = await _userManager.FindByNameAsync(lookup)
            ?? await _userManager.FindByEmailAsync(lookup);

        if (user is null || !user.IsActive)
        {
            _logger.LogWarning(
                "Failed admin login attempt for unknown or inactive account '{Username}' from IP '{Ip}'.",
                lookup,
                clientIp ?? "unknown");

            return Result<ApplicationUser>.Failure(
                "Invalid username or password.",
                ErrorKind.Validation,
                "INVALID_CREDENTIALS");
        }

        bool isStaff = await _userManager.IsInRoleAsync(user, UserRoleNames.SuperAdmin)
            || await _userManager.IsInRoleAsync(user, UserRoleNames.Admin);

        if (!isStaff)
        {
            _logger.LogWarning(
                "Non-staff account '{Username}' attempted to access Admin area from IP '{Ip}'.",
                lookup,
                clientIp ?? "unknown");

            return Result<ApplicationUser>.Failure(
                "Access is restricted to authorized BRASA staff.",
                ErrorKind.Forbidden,
                "ADMIN_ROLE_REQUIRED");
        }

        IdentitySignInResult signInResult = await _signInManager.CheckPasswordSignInAsync(
            user,
            password,
            lockoutOnFailure: true);

        if (signInResult.IsLockedOut)
        {
            _logger.LogWarning(
                "Locked-out admin login attempt for '{Username}' from IP '{Ip}'.",
                lookup,
                clientIp ?? "unknown");

            return Result<ApplicationUser>.Failure(
                "Too many failed login attempts. Account is temporarily locked for 15 minutes.",
                ErrorKind.Forbidden,
                "ADMIN_LOCKED_OUT");
        }

        if (!signInResult.Succeeded)
        {
            int failedCount = await _userManager.GetAccessFailedCountAsync(user);
            int maxAttempts = _userManager.Options.Lockout.MaxFailedAccessAttempts;
            int remaining = Math.Max(0, maxAttempts - failedCount);

            _logger.LogWarning(
                "Failed admin login attempt {Failed}/{Max} for '{Username}' from IP '{Ip}'.",
                failedCount,
                maxAttempts,
                lookup,
                clientIp ?? "unknown");

            return Result<ApplicationUser>.Failure(
                $"Invalid username or password. {remaining} attempt(s) remaining before lockout.",
                ErrorKind.Validation,
                "INVALID_CREDENTIALS");
        }

        user.LastLoginUtc = _timeProvider.GetUtcNow().UtcDateTime;
        await _userManager.UpdateAsync(user);

        return Result<ApplicationUser>.Success(user);
    }

    /// <inheritdoc />
    public async Task<ClaimsPrincipal> CreatePrincipalAsync(ApplicationUser user)
    {
        ArgumentNullException.ThrowIfNull(user);

        IList<string> roles = await _userManager.GetRolesAsync(user);
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.UserName ?? user.Email ?? string.Empty),
            new(ClaimTypes.Email, user.Email ?? string.Empty),
            new(ClaimTypes.GivenName, user.FullName),
            new("sst", Brasa.Services.Implementations.TokenService.ComputeSecurityStampFingerprint(user.SecurityStamp))
        };

        foreach (string role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        return new ClaimsPrincipal(identity);
    }
}
