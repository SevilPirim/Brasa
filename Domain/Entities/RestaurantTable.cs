// File: Domain/Entities/RestaurantTable.cs
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Brasa.Domain.Enums;

namespace Brasa.Domain.Entities;

/// <summary>
/// Physical table or counter seat group rendered on the interactive SVG floor plan.
/// </summary>
public class RestaurantTable : BaseEntity
{
    /// <summary>Short unique table code (e.g., C1..C3, T1..T10, P1..P4).</summary>
    [Required(ErrorMessage = "Table code is required.")]
    [MaxLength(16, ErrorMessage = "Table code cannot exceed 16 characters.")]
    public string Code { get; set; } = string.Empty;

    /// <summary>Display label in English.</summary>
    [Required(ErrorMessage = "English table name is required.")]
    [MaxLength(80, ErrorMessage = "English table name cannot exceed 80 characters.")]
    public string NameEn { get; set; } = string.Empty;

    /// <summary>Display label in Azerbaijani.</summary>
    [Required(ErrorMessage = "Azerbaijani table name is required.")]
    [MaxLength(80, ErrorMessage = "Azerbaijani table name cannot exceed 80 characters.")]
    public string NameAz { get; set; } = string.Empty;

    /// <summary>Restaurant dining area containing the table.</summary>
    public DiningArea Area { get; set; }

    /// <summary>Maximum number of seated guests.</summary>
    [Range(1, 20, ErrorMessage = "Capacity must be between 1 and 20 seats.")]
    public int Capacity { get; set; }

    /// <summary>SVG floor-plan X coordinate.</summary>
    [Range(0, 2000, ErrorMessage = "Floor plan X must be between 0 and 2000.")]
    public int FloorPlanX { get; set; }

    /// <summary>SVG floor-plan Y coordinate.</summary>
    [Range(0, 2000, ErrorMessage = "Floor plan Y must be between 0 and 2000.")]
    public int FloorPlanY { get; set; }

    /// <summary>SVG floor-plan element width.</summary>
    [Range(10, 1000, ErrorMessage = "Floor plan width must be between 10 and 1000.")]
    public int FloorPlanWidth { get; set; }

    /// <summary>SVG floor-plan element height.</summary>
    [Range(10, 1000, ErrorMessage = "Floor plan height must be between 10 and 1000.")]
    public int FloorPlanHeight { get; set; }

    /// <summary>SVG shape hint ("rect", "round", or "counter").</summary>
    [Required(ErrorMessage = "Table shape is required.")]
    [MaxLength(20, ErrorMessage = "Table shape cannot exceed 20 characters.")]
    public string Shape { get; set; } = "rect";

    /// <summary>Whether the table is open for online reservations.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Display ordering index.</summary>
    [Range(0, 1000, ErrorMessage = "Sort order must be between 0 and 1000.")]
    public int SortOrder { get; set; }

    /// <summary>Reservations booked at this table.</summary>
    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();

    /// <summary>Gets the localized table display name.</summary>
    public string GetName(Language language) => LocalizedText.Pick(NameEn, NameAz, language);
}
