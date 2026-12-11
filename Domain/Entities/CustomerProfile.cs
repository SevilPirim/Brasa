// File: Domain/Entities/CustomerProfile.cs
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Brasa.Domain.Enums;

namespace Brasa.Domain.Entities;

/// <summary>
/// Customer-specific profile preferences and saved dining metadata linked 1:1 with <see cref="ApplicationUser"/>.
/// </summary>
public class CustomerProfile
{
    /// <summary>Primary surrogate identifier.</summary>
    [Key]
    public int Id { get; set; }

    /// <summary>Unique foreign key referencing the owning <see cref="ApplicationUser"/>.</summary>
    public int UserId { get; set; }

    /// <summary>Preferred contact phone number for reservations and delivery drivers.</summary>
    [MaxLength(32, ErrorMessage = "Phone cannot exceed 32 characters.")]
    public string? Phone { get; set; }

    /// <summary>Customer's default language preference.</summary>
    public Language DefaultLanguage { get; set; } = Language.En;

    /// <summary>Indicates whether the customer opted into hearth tasting and seasonal communications.</summary>
    public bool MarketingOptIn { get; set; }

    /// <summary>Saved dietary preferences or seating notes.</summary>
    [MaxLength(500, ErrorMessage = "Notes cannot exceed 500 characters.")]
    public string? Notes { get; set; }

    /// <summary>Owning user navigation.</summary>
    public ApplicationUser? User { get; set; }

    /// <summary>Saved delivery addresses associated with this profile.</summary>
    public ICollection<CustomerAddress> Addresses { get; set; } = new List<CustomerAddress>();
}
