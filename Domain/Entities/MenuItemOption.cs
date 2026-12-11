// File: Domain/Entities/MenuItemOption.cs
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Brasa.Domain.Enums;

namespace Brasa.Domain.Entities;

/// <summary>
/// Reusable customization option such as meat doneness, included side, or paid add-on.
/// </summary>
public class MenuItemOption : BaseEntity
{
    /// <summary>Unique machine-readable option code.</summary>
    [Required(ErrorMessage = "Option code is required.")]
    [MaxLength(60, ErrorMessage = "Option code cannot exceed 60 characters.")]
    public string Code { get; set; } = string.Empty;

    /// <summary>Option label in English.</summary>
    [Required(ErrorMessage = "English option name is required.")]
    [MaxLength(100, ErrorMessage = "English option name cannot exceed 100 characters.")]
    public string NameEn { get; set; } = string.Empty;

    /// <summary>Option label in Azerbaijani.</summary>
    [Required(ErrorMessage = "Azerbaijani option name is required.")]
    [MaxLength(100, ErrorMessage = "Azerbaijani option name cannot exceed 100 characters.")]
    public string NameAz { get; set; } = string.Empty;

    /// <summary>Option group classification (Doneness, Side, AddOn).</summary>
    public OptionType OptionType { get; set; }

    /// <summary>Dish group to which this option applies.</summary>
    public OptionApplicability Applicability { get; set; }

    /// <summary>Additional charge in US dollars (0 for included options).</summary>
    [Range(typeof(decimal), "0.00", "5000.00", ErrorMessage = "USD extra price must be between 0.00 and 5000.00.")]
    [Column(TypeName = "decimal(18,2)")]
    public decimal ExtraPriceUsd { get; set; }

    /// <summary>Additional charge in Azerbaijani manat (0 for included options).</summary>
    [Range(typeof(decimal), "0.00", "10000.00", ErrorMessage = "AZN extra price must be between 0.00 and 10000.00.")]
    [Column(TypeName = "decimal(18,2)")]
    public decimal ExtraPriceAzn { get; set; }

    /// <summary>Whether selecting an option of this type is mandatory when linked to a dish.</summary>
    public bool IsRequired { get; set; }

    /// <summary>Whether the option is currently active and selectable.</summary>
    public bool IsAvailable { get; set; } = true;

    /// <summary>Display ordering index within its option group.</summary>
    [Range(0, 1000, ErrorMessage = "Sort order must be between 0 and 1000.")]
    public int SortOrder { get; set; }

    /// <summary>Many-to-many join links to menu items.</summary>
    public ICollection<MenuItemOptionLink> ItemLinks { get; set; } = new List<MenuItemOptionLink>();

    /// <summary>Gets the localized option name.</summary>
    public string GetName(Language language) => LocalizedText.Pick(NameEn, NameAz, language);

    /// <summary>Gets the extra price in the currency corresponding to the specified language.</summary>
    public decimal GetExtraPrice(Language language) => Money.Pick(ExtraPriceUsd, ExtraPriceAzn, language);

    /// <summary>Gets the formatted extra price string (e.g., "$4.00" or "7.00 ₼").</summary>
    public string GetFormattedExtraPrice(Language language) => Money.Format(ExtraPriceUsd, ExtraPriceAzn, language);
}
