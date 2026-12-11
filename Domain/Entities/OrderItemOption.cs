// File: Domain/Entities/OrderItemOption.cs
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Brasa.Domain.Enums;

namespace Brasa.Domain.Entities;

/// <summary>
/// Immutable snapshot of a selected option name and extra price attached to an <see cref="OrderItem"/>.
/// </summary>
public class OrderItemOption : BaseEntity
{
    /// <summary>Foreign key to the parent order line.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Order item ID is required.")]
    public int OrderItemId { get; set; }

    /// <summary>Optional foreign key to the catalog option.</summary>
    public int? MenuItemOptionId { get; set; }

    /// <summary>Snapshot of the option category (Doneness, Side, AddOn).</summary>
    public OptionType OptionType { get; set; }

    /// <summary>Snapshot of the option label in English.</summary>
    [Required(ErrorMessage = "English option name snapshot is required.")]
    [MaxLength(100, ErrorMessage = "English option name cannot exceed 100 characters.")]
    public string OptionNameEn { get; set; } = string.Empty;

    /// <summary>Snapshot of the option label in Azerbaijani.</summary>
    [Required(ErrorMessage = "Azerbaijani option name snapshot is required.")]
    [MaxLength(100, ErrorMessage = "Azerbaijani option name cannot exceed 100 characters.")]
    public string OptionNameAz { get; set; } = string.Empty;

    /// <summary>Snapshot of the extra option price in USD.</summary>
    [Range(typeof(decimal), "0.00", "5000.00", ErrorMessage = "USD extra price cannot be negative.")]
    [Column(TypeName = "decimal(18,2)")]
    public decimal ExtraPriceUsd { get; set; }

    /// <summary>Snapshot of the extra option price in AZN.</summary>
    [Range(typeof(decimal), "0.00", "10000.00", ErrorMessage = "AZN extra price cannot be negative.")]
    [Column(TypeName = "decimal(18,2)")]
    public decimal ExtraPriceAzn { get; set; }

    /// <summary>Parent order item navigation.</summary>
    public OrderItem? OrderItem { get; set; }

    /// <summary>Optional source option navigation.</summary>
    public MenuItemOption? MenuItemOption { get; set; }

    /// <summary>Gets the localized snapshot option name.</summary>
    public string GetName(Language language) => LocalizedText.Pick(OptionNameEn, OptionNameAz, language);

    /// <summary>Gets the snapshot extra price in the currency matching <paramref name="language"/>.</summary>
    public decimal GetExtraPrice(Language language) => Money.Pick(ExtraPriceUsd, ExtraPriceAzn, language);

    /// <summary>Gets the formatted extra price string.</summary>
    public string GetFormattedExtraPrice(Language language) => Money.Format(ExtraPriceUsd, ExtraPriceAzn, language);
}
