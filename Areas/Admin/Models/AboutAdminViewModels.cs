// File: Areas/Admin/Models/AboutAdminViewModels.cs
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Brasa.Areas.Admin.Models;

/// <summary>
/// Editable About statistic row supporting dynamic add, remove, and reorder in Admin.
/// </summary>
public sealed class AboutStatEditModel
{
    /// <summary>Existing stat ID (0 for newly added rows).</summary>
    public int Id { get; set; }

    /// <summary>Formatted statistic display value.</summary>
    [Required(ErrorMessage = "Stat value is required.")]
    [MaxLength(40, ErrorMessage = "Stat value cannot exceed 40 characters.")]
    public string Value { get; set; } = string.Empty;

    /// <summary>Label in English.</summary>
    [Required(ErrorMessage = "English stat label is required.")]
    [MaxLength(100, ErrorMessage = "English stat label cannot exceed 100 characters.")]
    public string LabelEn { get; set; } = string.Empty;

    /// <summary>Label in Azerbaijani.</summary>
    [Required(ErrorMessage = "Azerbaijani stat label is required.")]
    [MaxLength(100, ErrorMessage = "Azerbaijani stat label cannot exceed 100 characters.")]
    public string LabelAz { get; set; } = string.Empty;

    /// <summary>Optional unit suffix in English.</summary>
    [MaxLength(40, ErrorMessage = "English unit cannot exceed 40 characters.")]
    public string? UnitEn { get; set; }

    /// <summary>Optional unit suffix in Azerbaijani.</summary>
    [MaxLength(40, ErrorMessage = "Azerbaijani unit cannot exceed 40 characters.")]
    public string? UnitAz { get; set; }

    /// <summary>Display ordering index.</summary>
    public int SortOrder { get; set; }
}

/// <summary>
/// Bilingual Admin CMS editor view model for the About section and its statistic cards.
/// </summary>
public sealed class AboutSectionEditViewModel
{
    /// <summary>AboutSection primary key.</summary>
    public int Id { get; set; }

    /// <summary>Headline in English.</summary>
    [Required(ErrorMessage = "English title is required.")]
    [MaxLength(160, ErrorMessage = "English title cannot exceed 160 characters.")]
    public string TitleEn { get; set; } = string.Empty;

    /// <summary>Headline in Azerbaijani.</summary>
    [Required(ErrorMessage = "Azerbaijani title is required.")]
    [MaxLength(160, ErrorMessage = "Azerbaijani title cannot exceed 160 characters.")]
    public string TitleAz { get; set; } = string.Empty;

    /// <summary>Optional subtitle in English.</summary>
    [MaxLength(240, ErrorMessage = "English subtitle cannot exceed 240 characters.")]
    public string? SubtitleEn { get; set; }

    /// <summary>Optional subtitle in Azerbaijani.</summary>
    [MaxLength(240, ErrorMessage = "Azerbaijani subtitle cannot exceed 240 characters.")]
    public string? SubtitleAz { get; set; }

    /// <summary>Story paragraph 1 in English.</summary>
    [Required(ErrorMessage = "English story paragraph 1 is required.")]
    [MaxLength(1500)]
    public string StoryParagraph1En { get; set; } = string.Empty;

    /// <summary>Story paragraph 1 in Azerbaijani.</summary>
    [Required(ErrorMessage = "Azerbaijani story paragraph 1 is required.")]
    [MaxLength(1500)]
    public string StoryParagraph1Az { get; set; } = string.Empty;

    /// <summary>Story paragraph 2 in English.</summary>
    [Required(ErrorMessage = "English story paragraph 2 is required.")]
    [MaxLength(1500)]
    public string StoryParagraph2En { get; set; } = string.Empty;

    /// <summary>Story paragraph 2 in Azerbaijani.</summary>
    [Required(ErrorMessage = "Azerbaijani story paragraph 2 is required.")]
    [MaxLength(1500)]
    public string StoryParagraph2Az { get; set; } = string.Empty;

    /// <summary>Story paragraph 3 in English.</summary>
    [Required(ErrorMessage = "English story paragraph 3 is required.")]
    [MaxLength(1500)]
    public string StoryParagraph3En { get; set; } = string.Empty;

    /// <summary>Story paragraph 3 in Azerbaijani.</summary>
    [Required(ErrorMessage = "Azerbaijani story paragraph 3 is required.")]
    [MaxLength(1500)]
    public string StoryParagraph3Az { get; set; } = string.Empty;

    /// <summary>Culinary philosophy statement in English.</summary>
    [Required(ErrorMessage = "English philosophy text is required.")]
    [MaxLength(1000)]
    public string PhilosophyEn { get; set; } = string.Empty;

    /// <summary>Culinary philosophy statement in Azerbaijani.</summary>
    [Required(ErrorMessage = "Azerbaijani philosophy text is required.")]
    [MaxLength(1000)]
    public string PhilosophyAz { get; set; } = string.Empty;

    /// <summary>Executive chef name.</summary>
    [Required(ErrorMessage = "Chef name is required.")]
    [MaxLength(120)]
    public string ChefName { get; set; } = string.Empty;

    /// <summary>Chef role title in English.</summary>
    [Required(ErrorMessage = "English chef role is required.")]
    [MaxLength(120)]
    public string ChefRoleEn { get; set; } = string.Empty;

    /// <summary>Chef role title in Azerbaijani.</summary>
    [Required(ErrorMessage = "Azerbaijani chef role is required.")]
    [MaxLength(120)]
    public string ChefRoleAz { get; set; } = string.Empty;

    /// <summary>Chef quote in English.</summary>
    [Required(ErrorMessage = "English chef quote is required.")]
    [MaxLength(600)]
    public string ChefQuoteEn { get; set; } = string.Empty;

    /// <summary>Chef quote in Azerbaijani.</summary>
    [Required(ErrorMessage = "Azerbaijani chef quote is required.")]
    [MaxLength(600)]
    public string ChefQuoteAz { get; set; } = string.Empty;

    /// <summary>Primary editorial photograph URL.</summary>
    [Required(ErrorMessage = "Primary image URL is required.")]
    [MaxLength(500)]
    public string PrimaryImageUrl { get; set; } = string.Empty;

    /// <summary>Optional secondary interior photograph URL.</summary>
    [MaxLength(500)]
    public string? SecondaryImageUrl { get; set; }

    /// <summary>Optional chef portrait photograph URL.</summary>
    [MaxLength(500)]
    public string? ChefImageUrl { get; set; }

    /// <summary>Ordered list of statistic rows.</summary>
    public List<AboutStatEditModel> Stats { get; set; } = new();
}
