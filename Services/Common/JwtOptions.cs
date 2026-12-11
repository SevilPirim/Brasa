// File: Services/Common/JwtOptions.cs
using System.ComponentModel.DataAnnotations;

namespace Brasa.Services.Common;

/// <summary>
/// Configuration options for JWT access token signing and refresh token lifetimes, bound from <c>Jwt</c>.
/// </summary>
public sealed class JwtOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "Jwt";

    /// <summary>Token issuer identifier (<c>iss</c>).</summary>
    [Required]
    public string Issuer { get; set; } = "Brasa.Api";

    /// <summary>Token audience identifier (<c>aud</c>).</summary>
    [Required]
    public string Audience { get; set; } = "Brasa.Client";

    /// <summary>
    /// Symmetric HMAC-SHA256 secret (at least 32 characters). Configure via dotnet user-secrets outside local development.
    /// </summary>
    [Required]
    [MinLength(32, ErrorMessage = "Jwt:SigningKey must be at least 32 characters long.")]
    public string SigningKey { get; set; } = "replace-with-user-secrets-min-32-chars-brasa-hearth-signing-key-2026";

    /// <summary>Access token lifetime in minutes (default 30 minutes).</summary>
    [Range(5, 1440)]
    public int AccessTokenMinutes { get; set; } = 30;

    /// <summary>Refresh token lifetime in days (default 14 days).</summary>
    [Range(1, 90)]
    public int RefreshTokenDays { get; set; } = 14;
}
