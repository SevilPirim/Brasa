// File: Domain/Entities/AboutStat.cs
using System.ComponentModel.DataAnnotations;
using Brasa.Domain.Enums;

namespace Brasa.Domain.Entities;

/// <summary>
/// Single statistic card belonging to the About CMS section (e.g., years, seats, hours of oak burn).
/// </summary>
public class AboutStat : BaseEntity
{
    /// <summary>Foreign key to the parent About section.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "AboutSection ID is required.")]
    public int AboutSectionId { get; set; }

    /// <summary>Formatted numeric or display value (e.g., "12+", "70", "14,000").</summary>
    [Required(ErrorMessage = "Stat value is required.")]
    [MaxLength(40, ErrorMessage = "Stat value cannot exceed 40 characters.")]
    public string Value { get; set; } = string.Empty;

    /// <summary>Stat label in English.</summary>
    [Required(ErrorMessage = "English stat label is required.")]
    [MaxLength(100, ErrorMessage = "English stat label cannot exceed 100 characters.")]
    public string LabelEn { get; set; } = string.Empty;

    /// <summary>Stat label in Azerbaijani.</summary>
    [Required(ErrorMessage = "Azerbaijani stat label is required.")]
    [MaxLength(100, ErrorMessage = "Azerbaijani stat label cannot exceed 100 characters.")]
    public string LabelAz { get; set; } = string.Empty;

    /// <summary>Optional unit suffix in English.</summary>
    [MaxLength(40, ErrorMessage = "English stat unit cannot exceed 40 characters.")]
    public string? UnitEn { get; set; }

    /// <summary>Optional unit suffix in Azerbaijani.</summary>
    [MaxLength(40, ErrorMessage = "Azerbaijani stat unit cannot exceed 40 characters.")]
    public string? UnitAz { get; set; }

    /// <summary>Display ordering index (ascending).</summary>
    [Range(0, 100, ErrorMessage = "Sort order must be between 0 and 100.")]
    public int SortOrder { get; set; }

    /// <summary>Parent About section navigation.</summary>
    public AboutSection? AboutSection { get; set; }

    /// <summary>Gets the localized stat label.</summary>
    public string GetLabel(Language language) => LocalizedText.Pick(LabelEn, LabelAz, language);

    /// <summary>Gets the localized optional unit suffix.</summary>
    public string? GetUnit(Language language) => LocalizedText.PickOptional(UnitEn, UnitAz, language);
}
