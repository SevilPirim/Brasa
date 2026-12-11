// File: Domain/Entities/RefreshToken.cs
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Brasa.Domain.Entities;

/// <summary>
/// Persisted SHA-256 hashed JWT refresh token supporting single-use rotation and revocation.
/// </summary>
public class RefreshToken
{
    /// <summary>Primary surrogate identifier.</summary>
    [Key]
    public int Id { get; set; }

    /// <summary>Owner user foreign key.</summary>
    public int UserId { get; set; }

    /// <summary>Hex-encoded SHA-256 hash of the opaque refresh token.</summary>
    [Required(ErrorMessage = "Token hash is required.")]
    [MaxLength(128, ErrorMessage = "Token hash cannot exceed 128 characters.")]
    public string TokenHash { get; set; } = string.Empty;

    /// <summary>UTC expiration timestamp for this refresh token.</summary>
    public DateTime ExpiresUtc { get; set; }

    /// <summary>UTC creation timestamp.</summary>
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

    /// <summary>UTC revocation or rotation timestamp, if no longer active.</summary>
    public DateTime? RevokedUtc { get; set; }

    /// <summary>SHA-256 hash of the replacement token issued during rotation.</summary>
    [MaxLength(128, ErrorMessage = "Replacement token hash cannot exceed 128 characters.")]
    public string? ReplacedByTokenHash { get; set; }

    /// <summary>Client IP address that originally created the token.</summary>
    [MaxLength(64, ErrorMessage = "CreatedByIp cannot exceed 64 characters.")]
    public string? CreatedByIp { get; set; }

    /// <summary>Owner user navigation.</summary>
    public ApplicationUser? User { get; set; }

    /// <summary>Indicates whether the token is past its expiration time.</summary>
    [NotMapped]
    public bool IsExpired => DateTime.UtcNow >= ExpiresUtc;

    /// <summary>Indicates whether the token has neither been revoked nor expired.</summary>
    [NotMapped]
    public bool IsActive => RevokedUtc is null && !IsExpired;
}
