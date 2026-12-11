// File: Domain/Entities/AuditLog.cs
using System;
using System.ComponentModel.DataAnnotations;

namespace Brasa.Domain.Entities;

/// <summary>
/// Persistent audit trail entry recording security, moderation, and administrative actions.
/// </summary>
public class AuditLog
{
    /// <summary>Primary surrogate identifier.</summary>
    [Key]
    public int Id { get; set; }

    /// <summary>Optional actor user identifier (null for anonymous or failed pre-auth events).</summary>
    public int? UserId { get; set; }

    /// <summary>Captured username or email of the actor at the time of the event.</summary>
    [Required(ErrorMessage = "UserName is required.")]
    [MaxLength(160, ErrorMessage = "UserName cannot exceed 160 characters.")]
    public string UserName { get; set; } = string.Empty;

    /// <summary>Captured role label of the actor (e.g., SuperAdmin, Admin, Customer, Anonymous).</summary>
    [Required(ErrorMessage = "Role is required.")]
    [MaxLength(40, ErrorMessage = "Role cannot exceed 40 characters.")]
    public string Role { get; set; } = string.Empty;

    /// <summary>Short canonical action verb (e.g., AdminCreated, OrderStatusAdvanced, SettingsUpdated).</summary>
    [Required(ErrorMessage = "Action is required.")]
    [MaxLength(100, ErrorMessage = "Action cannot exceed 100 characters.")]
    public string Action { get; set; } = string.Empty;

    /// <summary>Target domain entity name affected by the action.</summary>
    [Required(ErrorMessage = "EntityName is required.")]
    [MaxLength(80, ErrorMessage = "EntityName cannot exceed 80 characters.")]
    public string EntityName { get; set; } = string.Empty;

    /// <summary>String representation of the target entity primary key, if applicable.</summary>
    [MaxLength(64, ErrorMessage = "EntityId cannot exceed 64 characters.")]
    public string? EntityId { get; set; }

    /// <summary>Structured JSON payload describing changed values or request metadata.</summary>
    [Required]
    public string DetailsJson { get; set; } = "{}";

    /// <summary>Originating client IP address when available.</summary>
    [MaxLength(64, ErrorMessage = "Ip cannot exceed 64 characters.")]
    public string? Ip { get; set; }

    /// <summary>UTC timestamp when the audit record was recorded.</summary>
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>Optional actor user navigation.</summary>
    public ApplicationUser? User { get; set; }
}
