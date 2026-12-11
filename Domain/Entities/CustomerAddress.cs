// File: Domain/Entities/CustomerAddress.cs
using System.ComponentModel.DataAnnotations;

namespace Brasa.Domain.Entities;

/// <summary>
/// Saved delivery destination attached to a <see cref="CustomerProfile"/>.
/// </summary>
public class CustomerAddress
{
    /// <summary>Primary surrogate identifier.</summary>
    [Key]
    public int Id { get; set; }

    /// <summary>Owning customer profile foreign key.</summary>
    public int CustomerProfileId { get; set; }

    /// <summary>Short label such as Home or Office.</summary>
    [Required(ErrorMessage = "Address label is required.")]
    [MaxLength(60, ErrorMessage = "Label cannot exceed 60 characters.")]
    public string Label { get; set; } = string.Empty;

    /// <summary>Primary street address line.</summary>
    [Required(ErrorMessage = "Address line 1 is required.")]
    [MaxLength(200, ErrorMessage = "Line1 cannot exceed 200 characters.")]
    public string Line1 { get; set; } = string.Empty;

    /// <summary>Optional apartment, suite, or building entrance line.</summary>
    [MaxLength(200, ErrorMessage = "Line2 cannot exceed 200 characters.")]
    public string? Line2 { get; set; }

    /// <summary>Optional courier instructions (e.g., gate code or concierge desk).</summary>
    [MaxLength(300, ErrorMessage = "Instructions cannot exceed 300 characters.")]
    public string? Instructions { get; set; }

    /// <summary>Optional WGS84 latitude coordinate.</summary>
    public decimal? Latitude { get; set; }

    /// <summary>Optional WGS84 longitude coordinate.</summary>
    public decimal? Longitude { get; set; }

    /// <summary>Indicates whether this address is pre-selected during checkout.</summary>
    public bool IsDefault { get; set; }

    /// <summary>Owning customer profile navigation.</summary>
    public CustomerProfile? CustomerProfile { get; set; }
}
