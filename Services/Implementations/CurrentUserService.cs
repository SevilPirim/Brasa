// File: Services/Implementations/CurrentUserService.cs
using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Brasa.Domain.Enums;
using Brasa.Services.Interfaces;
using Microsoft.AspNetCore.Http;

namespace Brasa.Services.Implementations;

/// <summary>
/// Reads caller user ID, role, IP address, and active language cleanly across JWT Bearer and Cookie principals.
/// </summary>
public sealed class CurrentUserService : ICurrentUser
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILocalizationService _localization;

    /// <summary>
    /// Initializes a new <see cref="CurrentUserService"/>.
    /// </summary>
    public CurrentUserService(
        IHttpContextAccessor httpContextAccessor,
        ILocalizationService localization)
    {
        _httpContextAccessor = httpContextAccessor;
        _localization = localization;
    }

    /// <inheritdoc />
    public bool IsAuthenticated =>
        _httpContextAccessor.HttpContext?.User?.Identity?.IsAuthenticated == true;

    /// <inheritdoc />
    public int? UserId
    {
        get
        {
            ClaimsPrincipal? user = _httpContextAccessor.HttpContext?.User;
            string? raw = user?.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? user?.FindFirstValue(JwtRegisteredClaimNames.Sub);

            return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed)
                ? parsed
                : null;
        }
    }

    /// <inheritdoc />
    public string? Role
    {
        get
        {
            ClaimsPrincipal? user = _httpContextAccessor.HttpContext?.User;
            return user?.FindFirstValue(ClaimTypes.Role)
                ?? user?.FindFirstValue("role");
        }
    }

    /// <inheritdoc />
    public string? UserName
    {
        get
        {
            ClaimsPrincipal? user = _httpContextAccessor.HttpContext?.User;
            return user?.FindFirstValue(JwtRegisteredClaimNames.Email)
                ?? user?.FindFirstValue(ClaimTypes.Email)
                ?? user?.FindFirstValue(JwtRegisteredClaimNames.Name)
                ?? user?.FindFirstValue(ClaimTypes.Name)
                ?? user?.Identity?.Name;
        }
    }

    /// <inheritdoc />
    public string Ip =>
        _httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    /// <inheritdoc />
    public Language Language
    {
        get
        {
            HttpContext? context = _httpContextAccessor.HttpContext;
            if (context is not null &&
                context.Request.Query.TryGetValue("lang", out var queryLang) &&
                !string.IsNullOrWhiteSpace(queryLang.ToString()))
            {
                return _localization.ParseLanguage(queryLang.ToString(), _localization.GetCurrentLanguage());
            }

            string? claimLang = context?.User?.FindFirstValue("lang");
            if (!string.IsNullOrWhiteSpace(claimLang))
            {
                return _localization.ParseLanguage(claimLang, _localization.GetCurrentLanguage());
            }

            return _localization.GetCurrentLanguage();
        }
    }
}
