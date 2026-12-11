// File: Domain/Entities/OrderItem.cs
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Brasa.Domain.Enums;

namespace Brasa.Domain.Entities;

/// <summary>
/// Snapshot of an ordered dish or gift card line item at purchase time (EN + AZ names and prices).
/// </summary>
public class OrderItem : BaseEntity
{
    /// <summary>Foreign key to the parent order.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Order ID is required.")]
    public int OrderId { get; set; }

    /// <summary>Optional foreign key to the source menu item (null for gift card lines or removed dishes).</summary>
    public int? MenuItemId { get; set; }

    /// <summary>True when this line item represents a purchased digital gift card.</summary>
    public bool IsGiftCard { get; set; }

    /// <summary>Snapshot of the item name in English at purchase time.</summary>
    [Required(ErrorMessage = "English item name snapshot is required.")]
    [MaxLength(140, ErrorMessage = "English item name cannot exceed 140 characters.")]
    public string ItemNameEn { get; set; } = string.Empty;

    /// <summary>Snapshot of the item name in Azerbaijani at purchase time.</summary>
    [Required(ErrorMessage = "Azerbaijani item name snapshot is required.")]
    [MaxLength(140, ErrorMessage = "Azerbaijani item name cannot exceed 140 characters.")]
    public string ItemNameAz { get; set; } = string.Empty;

    /// <summary>Ordered quantity.</summary>
    [Range(1, 99, ErrorMessage = "Quantity must be between 1 and 99.")]
    public int Quantity { get; set; } = 1;

    /// <summary>Snapshot of the base unit price in USD.</summary>
    [Range(typeof(decimal), "0.00", "50000.00", ErrorMessage = "USD unit price cannot be negative.")]
    [Column(TypeName = "decimal(18,2)")]
    public decimal UnitPriceUsd { get; set; }

    /// <summary>Snapshot of the base unit price in AZN.</summary>
    [Range(typeof(decimal), "0.00", "100000.00", ErrorMessage = "AZN unit price cannot be negative.")]
    [Column(TypeName = "decimal(18,2)")]
    public decimal UnitPriceAzn { get; set; }

    /// <summary>Sum of selected option extra charges per unit in USD.</summary>
    [Range(typeof(decimal), "0.00", "50000.00", ErrorMessage = "USD options price cannot be negative.")]
    [Column(TypeName = "decimal(18,2)")]
    public decimal OptionsUnitPriceUsd { get; set; }

    /// <summary>Sum of selected option extra charges per unit in AZN.</summary>
    [Range(typeof(decimal), "0.00", "100000.00", ErrorMessage = "AZN options price cannot be negative.")]
    [Column(TypeName = "decimal(18,2)")]
    public decimal OptionsUnitPriceAzn { get; set; }

    /// <summary>Snapshot line total in USD: Quantity * (UnitPriceUsd + OptionsUnitPriceUsd).</summary>
    [Range(typeof(decimal), "0.00", "500000.00", ErrorMessage = "USD line total cannot be negative.")]
    [Column(TypeName = "decimal(18,2)")]
    public decimal LineTotalUsd { get; set; }

    /// <summary>Snapshot line total in AZN: Quantity * (UnitPriceAzn + OptionsUnitPriceAzn).</summary>
    [Range(typeof(decimal), "0.00", "1000000.00", ErrorMessage = "AZN line total cannot be negative.")]
    [Column(TypeName = "decimal(18,2)")]
    public decimal LineTotalAzn { get; set; }

    /// <summary>Optional guest preparation note for this dish.</summary>
    [MaxLength(300, ErrorMessage = "Special instructions cannot exceed 300 characters.")]
    public string? SpecialInstructions { get; set; }

    /// <summary>Parent order navigation.</summary>
    public Order? Order { get; set; }

    /// <summary>Optional source menu item navigation.</summary>
    public MenuItem? MenuItem { get; set; }

    /// <summary>Snapshot list of customization options chosen for this order line.</summary>
    public ICollection<OrderItemOption> Options { get; set; } = new List<OrderItemOption>();

    /// <summary>Generated gift card record when <see cref="IsGiftCard"/> is true.</summary>
    public GiftCard? GiftCard { get; set; }

    /// <summary>Gets the localized snapshot item name.</summary>
    public string GetName(Language language) => LocalizedText.Pick(ItemNameEn, ItemNameAz, language);

    /// <summary>Gets the base unit price in the currency matching <paramref name="language"/>.</summary>
    public decimal GetUnitPrice(Language language) => Money.Pick(UnitPriceUsd, UnitPriceAzn, language);

    /// <summary>Gets the per-unit options surcharge in the currency matching <paramref name="language"/>.</summary>
    public decimal GetOptionsUnitPrice(Language language) => Money.Pick(OptionsUnitPriceUsd, OptionsUnitPriceAzn, language);

    /// <summary>Gets the line total in the currency matching <paramref name="language"/>.</summary>
    public decimal GetLineTotal(Language language) => Money.Pick(LineTotalUsd, LineTotalAzn, language);

    /// <summary>Gets the formatted base unit price string.</summary>
    public string GetFormattedUnitPrice(Language language) => Money.Format(UnitPriceUsd, UnitPriceAzn, language);

    /// <summary>Gets the formatted line total string.</summary>
    public string GetFormattedLineTotal(Language language) => Money.Format(LineTotalUsd, LineTotalAzn, language);
}
