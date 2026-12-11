// File: Services/DTOs/AuthDtos.cs
using System;
using System.ComponentModel.DataAnnotations;
using Brasa.Domain.Enums;

namespace Brasa.Services.DTOs;

/// <summary>
/// Customer self-registration payload for <c>POST /api/auth/register</c>.
/// </summary>
public sealed class RegisterRequest
{
    /// <summary>Customer full name.</summary>
    /// <example>Aysel Hasanova</example>
    [Required(ErrorMessage = "Full name is required.")]
    [MaxLength(120, ErrorMessage = "Full name cannot exceed 120 characters.")]
    public string FullName { get; set; } = string.Empty;

    /// <summary>Unique account email address.</summary>
    /// <example>guest.ember@brasa.test</example>
    [Required(ErrorMessage = "Email address is required.")]
    [EmailAddress(ErrorMessage = "Email format is invalid.")]
    [MaxLength(160, ErrorMessage = "Email cannot exceed 160 characters.")]
    public string Email { get; set; } = string.Empty;

    /// <summary>Password (minimum 8 characters, at least 1 uppercase, 1 lowercase, and 1 digit).</summary>
    /// <example>Customer#2025</example>
    [Required(ErrorMessage = "Password is required.")]
    [MinLength(8, ErrorMessage = "Password must be at least 8 characters.")]
    [MaxLength(128, ErrorMessage = "Password cannot exceed 128 characters.")]
    [RegularExpression(
        @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).{8,}$",
        ErrorMessage = "Password must contain at least 8 characters, one uppercase letter, one lowercase letter, and one digit.")]
    public string Password { get; set; } = string.Empty;

    /// <summary>Optional customer contact phone number.</summary>
    /// <example>+994501112233</example>
    [MaxLength(32, ErrorMessage = "Phone cannot exceed 32 characters.")]
    public string? Phone { get; set; }

    /// <summary>Preferred interface language (defaults to request language if omitted).</summary>
    /// <example>En</example>
    public Language? Language { get; set; }

    /// <summary>Indicates whether the guest opts into seasonal tasting updates.</summary>
    /// <example>true</example>
    public bool MarketingOptIn { get; set; }
}

/// <summary>
/// Sign-in credentials payload for <c>POST /api/auth/login</c>.
/// </summary>
public sealed class LoginRequest
{
    /// <summary>Registered email address (or staff username).</summary>
    /// <example>aysel@brasa.test</example>
    [Required(ErrorMessage = "Email or username is required.")]
    [MaxLength(160, ErrorMessage = "Email or username cannot exceed 160 characters.")]
    public string Email { get; set; } = string.Empty;

    /// <summary>Account plaintext password submitted over HTTPS.</summary>
    /// <example>Customer#2025</example>
    [Required(ErrorMessage = "Password is required.")]
    [MaxLength(128, ErrorMessage = "Password cannot exceed 128 characters.")]
    public string Password { get; set; } = string.Empty;
}

/// <summary>
/// Refresh token rotation payload for <c>POST /api/auth/refresh</c>.
/// </summary>
public sealed class RefreshRequest
{
    /// <summary>Opaque refresh token returned from a prior authentication or refresh response.</summary>
    /// <example>dGhpcyBpcyBhIHNhbXBsZSByZWZyZXNoIHRva2Vu</example>
    [Required(ErrorMessage = "Refresh token is required.")]
    [MaxLength(512, ErrorMessage = "Refresh token length is invalid.")]
    public string RefreshToken { get; set; } = string.Empty;
}

/// <summary>
/// Optional logout payload specifying a single refresh token to revoke.
/// When omitted, all active refresh tokens for the authenticated user are revoked.
/// </summary>
public sealed class LogoutRequest
{
    /// <summary>Optional specific refresh token to revoke instead of revoking all sessions.</summary>
    /// <example>dGhpcyBpcyBhIHNhbXBsZSByZWZyZXNoIHRva2Vu</example>
    [MaxLength(512, ErrorMessage = "Refresh token length is invalid.")]
    public string? RefreshToken { get; set; }
}

/// <summary>
/// Authenticated user password change payload for <c>POST /api/auth/change-password</c>.
/// </summary>
public sealed class ChangePasswordRequest
{
    /// <summary>Current account password.</summary>
    /// <example>Customer#2025</example>
    [Required(ErrorMessage = "Current password is required.")]
    [MaxLength(128, ErrorMessage = "Current password cannot exceed 128 characters.")]
    public string CurrentPassword { get; set; } = string.Empty;

    /// <summary>New password meeting BRASA complexity rules.</summary>
    /// <example>Customer#2026</example>
    [Required(ErrorMessage = "New password is required.")]
    [MinLength(8, ErrorMessage = "New password must be at least 8 characters.")]
    [MaxLength(128, ErrorMessage = "New password cannot exceed 128 characters.")]
    [RegularExpression(
        @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).{8,}$",
        ErrorMessage = "New password must contain at least 8 characters, one uppercase letter, one lowercase letter, and one digit.")]
    public string NewPassword { get; set; } = string.Empty;

    /// <summary>Confirmation matching <see cref="NewPassword"/>.</summary>
    /// <example>Customer#2026</example>
    [Required(ErrorMessage = "Password confirmation is required.")]
    [Compare(nameof(NewPassword), ErrorMessage = "Password confirmation does not match the new password.")]
    public string ConfirmNewPassword { get; set; } = string.Empty;
}

/// <summary>
/// Profile update payload for <c>PUT /api/auth/me</c>.
/// </summary>
public sealed class UpdateMeRequest
{
    /// <summary>Updated display full name.</summary>
    /// <example>Aysel Hasanova</example>
    [Required(ErrorMessage = "Full name is required.")]
    [MaxLength(120, ErrorMessage = "Full name cannot exceed 120 characters.")]
    public string FullName { get; set; } = string.Empty;

    /// <summary>Preferred interface language.</summary>
    /// <example>En</example>
    public Language Language { get; set; } = Language.En;

    /// <summary>Optional contact phone number.</summary>
    /// <example>+994501112233</example>
    [MaxLength(32, ErrorMessage = "Phone cannot exceed 32 characters.")]
    public string? Phone { get; set; }

    /// <summary>Whether the user opts into seasonal promotional emails.</summary>
    /// <example>true</example>
    public bool MarketingOptIn { get; set; }

    /// <summary>Optional saved dining/dietary preference notes.</summary>
    /// <example>Prefers medium-rare wood-fired cuts and window banquette seating.</example>
    [MaxLength(500, ErrorMessage = "Notes cannot exceed 500 characters.")]
    public string? Notes { get; set; }

    /// <summary>Optional profile avatar URL.</summary>
    /// <example>https://images.unsplash.com/photo-1544005313-94ddf0286df2</example>
    [MaxLength(500, ErrorMessage = "Avatar URL cannot exceed 500 characters.")]
    [Url(ErrorMessage = "Avatar URL format is invalid.")]
    public string? AvatarUrl { get; set; }
}

/// <summary>
/// Compact authenticated user summary returned inside <see cref="AuthResponse"/>.
/// </summary>
public sealed record AuthUserDto(
    int Id,
    string Email,
    string FullName,
    string Role,
    Language Language);

/// <summary>
/// Authentication response containing JWT access token, expiration timestamp, refresh token, and user summary.
/// </summary>
public sealed record AuthResponse(
    string AccessToken,
    DateTime ExpiresUtc,
    string RefreshToken,
    AuthUserDto User);

/// <summary>
/// Full caller account and customer profile snapshot returned by <c>GET /api/auth/me</c> and <c>PUT /api/auth/me</c>.
/// </summary>
public sealed record MeResponse(
    int Id,
    string Email,
    string FullName,
    string Role,
    Language Language,
    bool IsActive,
    DateTime CreatedAtUtc,
    DateTime? LastLoginUtc,
    string? AvatarUrl,
    string? Phone,
    bool MarketingOptIn,
    string? Notes);
