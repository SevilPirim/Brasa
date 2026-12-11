// File: Domain/Entities/OrderStatusHistory.cs
using System;
using System.ComponentModel.DataAnnotations;
using Brasa.Domain.Enums;

namespace Brasa.Domain.Entities;

/// <summary>
/// Audit log entry recording every status transition for an <see cref="Order"/>.
/// </summary>
public class OrderStatusHistory : BaseEntity
{
    /// <summary>Foreign key to the parent order.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Order ID is required.")]
    public int OrderId { get; set; }

    /// <summary>Recorded order status.</summary>
    public OrderStatus Status { get; set; }

    /// <summary>UTC timestamp when the transition occurred.</summary>
    public DateTime ChangedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>Actor identifier (e.g., "System" or admin username).</summary>
    [MaxLength(100, ErrorMessage = "ChangedBy cannot exceed 100 characters.")]
    public string? ChangedBy { get; set; }

    /// <summary>Optional bilingual status note in English.</summary>
    [MaxLength(300, ErrorMessage = "English note cannot exceed 300 characters.")]
    public string? NoteEn { get; set; }

    /// <summary>Optional bilingual status note in Azerbaijani.</summary>
    [MaxLength(300, ErrorMessage = "Azerbaijani note cannot exceed 300 characters.")]
    public string? NoteAz { get; set; }

    /// <summary>Parent order navigation.</summary>
    public Order? Order { get; set; }

    /// <summary>Gets the localized status transition note.</summary>
    public string? GetNote(Language language) => LocalizedText.PickOptional(NoteEn, NoteAz, language);
}
