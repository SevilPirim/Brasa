// File: Domain/Entities/RestaurantInfo.cs
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Brasa.Domain.Enums;

namespace Brasa.Domain.Entities;

/// <summary>
/// Restaurant contact details, operating hours, and map coordinates editable from Admin.
/// </summary>
public class RestaurantInfo : BaseEntity
{
    /// <summary>Restaurant brand title.</summary>
    [Required(ErrorMessage = "Brand name is required.")]
    [MaxLength(100, ErrorMessage = "Brand name cannot exceed 100 characters.")]
    public string BrandName { get; set; } = "BRASA";

    /// <summary>Universal venue address display text in English.</summary>
    [Required(ErrorMessage = "English address is required.")]
    [MaxLength(240, ErrorMessage = "English address cannot exceed 240 characters.")]
    public string AddressEn { get; set; } = string.Empty;

    /// <summary>Universal venue address display text in Azerbaijani.</summary>
    [Required(ErrorMessage = "Azerbaijani address is required.")]
    [MaxLength(240, ErrorMessage = "Azerbaijani address cannot exceed 240 characters.")]
    public string AddressAz { get; set; } = string.Empty;

    /// <summary>Public contact phone display string.</summary>
    [Required(ErrorMessage = "Phone is required.")]
    [MaxLength(40, ErrorMessage = "Phone cannot exceed 40 characters.")]
    public string Phone { get; set; } = string.Empty;

    /// <summary>Public contact email address.</summary>
    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Email format is invalid.")]
    [MaxLength(160, ErrorMessage = "Email cannot exceed 160 characters.")]
    public string Email { get; set; } = string.Empty;

    /// <summary>Human-readable working hours text in English.</summary>
    [Required(ErrorMessage = "English working hours text is required.")]
    [MaxLength(240, ErrorMessage = "English working hours text cannot exceed 240 characters.")]
    public string WorkingHoursEn { get; set; } = string.Empty;

    /// <summary>Human-readable working hours text in Azerbaijani.</summary>
    [Required(ErrorMessage = "Azerbaijani working hours text is required.")]
    [MaxLength(240, ErrorMessage = "Azerbaijani working hours text cannot exceed 240 characters.")]
    public string WorkingHoursAz { get; set; } = string.Empty;

    /// <summary>Daily opening time.</summary>
    public TimeSpan OpeningTime { get; set; }

    /// <summary>Daily kitchen last-order / closing time.</summary>
    public TimeSpan KitchenClosingTime { get; set; }

    /// <summary>Daily venue closing time.</summary>
    public TimeSpan ClosingTime { get; set; }

    /// <summary>Map marker latitude in decimal degrees.</summary>
    [Range(-90.0, 90.0, ErrorMessage = "Latitude must be between -90 and 90.")]
    [Column(TypeName = "decimal(9,6)")]
    public decimal Latitude { get; set; }

    /// <summary>Map marker longitude in decimal degrees.</summary>
    [Range(-180.0, 180.0, ErrorMessage = "Longitude must be between -180 and 180.")]
    [Column(TypeName = "decimal(9,6)")]
    public decimal Longitude { get; set; }

    /// <summary>Default interactive map zoom level.</summary>
    [Range(1, 20, ErrorMessage = "Map zoom must be between 1 and 20.")]
    public int MapZoom { get; set; } = 15;

    /// <summary>Optional Instagram profile URL.</summary>
    [MaxLength(300, ErrorMessage = "Instagram URL cannot exceed 300 characters.")]
    public string? InstagramUrl { get; set; }

    /// <summary>Optional footer tagline in English.</summary>
    [MaxLength(300, ErrorMessage = "English tagline cannot exceed 300 characters.")]
    public string? TaglineEn { get; set; }

    /// <summary>Optional footer tagline in Azerbaijani.</summary>
    [MaxLength(300, ErrorMessage = "Azerbaijani tagline cannot exceed 300 characters.")]
    public string? TaglineAz { get; set; }

    /// <summary>Gets the localized address text.</summary>
    public string GetAddress(Language language) => LocalizedText.Pick(AddressEn, AddressAz, language);

    /// <summary>Gets the localized working hours text.</summary>
    public string GetWorkingHours(Language language) => LocalizedText.Pick(WorkingHoursEn, WorkingHoursAz, language);

    /// <summary>Gets the localized optional footer tagline.</summary>
    public string? GetTagline(Language language) => LocalizedText.PickOptional(TaglineEn, TaglineAz, language);
}
