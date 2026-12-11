// File: Domain/Entities/AboutSection.cs
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Brasa.Domain.Enums;

namespace Brasa.Domain.Entities;

/// <summary>
/// Admin-editable bilingual CMS content for the About section and chef highlight.
/// </summary>
public class AboutSection : BaseEntity
{
    /// <summary>Section headline in English.</summary>
    [Required(ErrorMessage = "English title is required.")]
    [MaxLength(160, ErrorMessage = "English title cannot exceed 160 characters.")]
    public string TitleEn { get; set; } = string.Empty;

    /// <summary>Section headline in Azerbaijani.</summary>
    [Required(ErrorMessage = "Azerbaijani title is required.")]
    [MaxLength(160, ErrorMessage = "Azerbaijani title cannot exceed 160 characters.")]
    public string TitleAz { get; set; } = string.Empty;

    /// <summary>Optional kicker/subtitle in English.</summary>
    [MaxLength(240, ErrorMessage = "English subtitle cannot exceed 240 characters.")]
    public string? SubtitleEn { get; set; }

    /// <summary>Optional kicker/subtitle in Azerbaijani.</summary>
    [MaxLength(240, ErrorMessage = "Azerbaijani subtitle cannot exceed 240 characters.")]
    public string? SubtitleAz { get; set; }

    /// <summary>First story paragraph in English.</summary>
    [Required(ErrorMessage = "English story paragraph 1 is required.")]
    [MaxLength(1500, ErrorMessage = "Story paragraph cannot exceed 1500 characters.")]
    public string StoryParagraph1En { get; set; } = string.Empty;

    /// <summary>First story paragraph in Azerbaijani.</summary>
    [Required(ErrorMessage = "Azerbaijani story paragraph 1 is required.")]
    [MaxLength(1500, ErrorMessage = "Story paragraph cannot exceed 1500 characters.")]
    public string StoryParagraph1Az { get; set; } = string.Empty;

    /// <summary>Second story paragraph in English.</summary>
    [Required(ErrorMessage = "English story paragraph 2 is required.")]
    [MaxLength(1500, ErrorMessage = "Story paragraph cannot exceed 1500 characters.")]
    public string StoryParagraph2En { get; set; } = string.Empty;

    /// <summary>Second story paragraph in Azerbaijani.</summary>
    [Required(ErrorMessage = "Azerbaijani story paragraph 2 is required.")]
    [MaxLength(1500, ErrorMessage = "Story paragraph cannot exceed 1500 characters.")]
    public string StoryParagraph2Az { get; set; } = string.Empty;

    /// <summary>Third story paragraph in English.</summary>
    [Required(ErrorMessage = "English story paragraph 3 is required.")]
    [MaxLength(1500, ErrorMessage = "Story paragraph cannot exceed 1500 characters.")]
    public string StoryParagraph3En { get; set; } = string.Empty;

    /// <summary>Third story paragraph in Azerbaijani.</summary>
    [Required(ErrorMessage = "Azerbaijani story paragraph 3 is required.")]
    [MaxLength(1500, ErrorMessage = "Story paragraph cannot exceed 1500 characters.")]
    public string StoryParagraph3Az { get; set; } = string.Empty;

    /// <summary>Culinary fire philosophy statement in English.</summary>
    [Required(ErrorMessage = "English philosophy text is required.")]
    [MaxLength(1000, ErrorMessage = "Philosophy text cannot exceed 1000 characters.")]
    public string PhilosophyEn { get; set; } = string.Empty;

    /// <summary>Culinary fire philosophy statement in Azerbaijani.</summary>
    [Required(ErrorMessage = "Azerbaijani philosophy text is required.")]
    [MaxLength(1000, ErrorMessage = "Philosophy text cannot exceed 1000 characters.")]
    public string PhilosophyAz { get; set; } = string.Empty;

    /// <summary>Head chef full name.</summary>
    [Required(ErrorMessage = "Chef name is required.")]
    [MaxLength(120, ErrorMessage = "Chef name cannot exceed 120 characters.")]
    public string ChefName { get; set; } = string.Empty;

    /// <summary>Chef title/role in English.</summary>
    [Required(ErrorMessage = "English chef role is required.")]
    [MaxLength(120, ErrorMessage = "English chef role cannot exceed 120 characters.")]
    public string ChefRoleEn { get; set; } = string.Empty;

    /// <summary>Chef title/role in Azerbaijani.</summary>
    [Required(ErrorMessage = "Azerbaijani chef role is required.")]
    [MaxLength(120, ErrorMessage = "Azerbaijani chef role cannot exceed 120 characters.")]
    public string ChefRoleAz { get; set; } = string.Empty;

    /// <summary>Chef highlight quote in English.</summary>
    [Required(ErrorMessage = "English chef quote is required.")]
    [MaxLength(600, ErrorMessage = "English chef quote cannot exceed 600 characters.")]
    public string ChefQuoteEn { get; set; } = string.Empty;

    /// <summary>Chef highlight quote in Azerbaijani.</summary>
    [Required(ErrorMessage = "Azerbaijani chef quote is required.")]
    [MaxLength(600, ErrorMessage = "Azerbaijani chef quote cannot exceed 600 characters.")]
    public string ChefQuoteAz { get; set; } = string.Empty;

    /// <summary>Primary editorial photograph URL.</summary>
    [Required(ErrorMessage = "Primary image URL is required.")]
    [MaxLength(500, ErrorMessage = "Primary image URL cannot exceed 500 characters.")]
    public string PrimaryImageUrl { get; set; } = string.Empty;

    /// <summary>Optional secondary hearth/interior photograph URL.</summary>
    [MaxLength(500, ErrorMessage = "Secondary image URL cannot exceed 500 characters.")]
    public string? SecondaryImageUrl { get; set; }

    /// <summary>Optional chef portrait photograph URL.</summary>
    [MaxLength(500, ErrorMessage = "Chef image URL cannot exceed 500 characters.")]
    public string? ChefImageUrl { get; set; }

    /// <summary>Key highlight metrics displayed in the About section.</summary>
    public ICollection<AboutStat> Stats { get; set; } = new List<AboutStat>();

    /// <summary>Gets the localized section title.</summary>
    public string GetTitle(Language language) => LocalizedText.Pick(TitleEn, TitleAz, language);

    /// <summary>Gets the localized optional subtitle.</summary>
    public string? GetSubtitle(Language language) => LocalizedText.PickOptional(SubtitleEn, SubtitleAz, language);

    /// <summary>Gets localized story paragraph 1.</summary>
    public string GetStoryParagraph1(Language language) => LocalizedText.Pick(StoryParagraph1En, StoryParagraph1Az, language);

    /// <summary>Gets localized story paragraph 2.</summary>
    public string GetStoryParagraph2(Language language) => LocalizedText.Pick(StoryParagraph2En, StoryParagraph2Az, language);

    /// <summary>Gets localized story paragraph 3.</summary>
    public string GetStoryParagraph3(Language language) => LocalizedText.Pick(StoryParagraph3En, StoryParagraph3Az, language);

    /// <summary>Gets the localized culinary philosophy statement.</summary>
    public string GetPhilosophy(Language language) => LocalizedText.Pick(PhilosophyEn, PhilosophyAz, language);

    /// <summary>Gets the localized chef role title.</summary>
    public string GetChefRole(Language language) => LocalizedText.Pick(ChefRoleEn, ChefRoleAz, language);

    /// <summary>Gets the localized chef quote.</summary>
    public string GetChefQuote(Language language) => LocalizedText.Pick(ChefQuoteEn, ChefQuoteAz, language);
}
