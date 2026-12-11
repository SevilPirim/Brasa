// File: Domain/Entities/ContactMessage.cs
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Brasa.Domain.Enums;

namespace Brasa.Domain.Entities;

/// <summary>
/// Guest inquiry submitted through the public Contact section.
/// </summary>
public class ContactMessage : BaseEntity
{
    /// <summary>Sender full name.</summary>
    [Required(ErrorMessage = "Name is required.")]
    [MaxLength(120, ErrorMessage = "Name cannot exceed 120 characters.")]
    public string Name { get; set; } = string.Empty;

    /// <summary>Sender email address or phone number.</summary>
    [Required(ErrorMessage = "Email or phone contact is required.")]
    [MaxLength(160, ErrorMessage = "Contact cannot exceed 160 characters.")]
    public string Contact { get; set; } = string.Empty;

    /// <summary>Message subject line.</summary>
    [Required(ErrorMessage = "Subject is required.")]
    [MaxLength(160, ErrorMessage = "Subject cannot exceed 160 characters.")]
    public string Subject { get; set; } = string.Empty;

    /// <summary>Message body content.</summary>
    [Required(ErrorMessage = "Message body is required.")]
    [MaxLength(2000, ErrorMessage = "Message cannot exceed 2000 characters.")]
    public string Message { get; set; } = string.Empty;

    /// <summary>Whether an administrator has read the message.</summary>
    public bool IsRead { get; set; }

    /// <summary>UTC timestamp when the message was first marked as read.</summary>
    public DateTime? ReadAtUtc { get; set; }

    /// <summary>Language active when the guest submitted the inquiry.</summary>
    public Language Language { get; set; } = Language.En;

    /// <summary>Convenience alias exposing <see cref="BaseEntity.CreatedAtUtc"/>.</summary>
    [NotMapped]
    public DateTime CreatedAt => CreatedAtUtc;
}
