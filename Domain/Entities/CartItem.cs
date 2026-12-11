// File: Domain/Entities/CartItem.cs
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Brasa.Domain.Entities;

/// <summary>
/// Individual dish or digital gift card line item inside a <see cref="Cart"/>.
/// </summary>
public class CartItem
{
    /// <summary>Primary surrogate identifier.</summary>
    [Key]
    public int Id { get; set; }

    /// <summary>Parent cart foreign key.</summary>
    public int CartId { get; set; }

    /// <summary>Optional menu item foreign key when <see cref="IsGiftCard"/> is false.</summary>
    public int? MenuItemId { get; set; }

    /// <summary>True when this cart line represents a digital gift card purchase rather than a dish.</summary>
    public bool IsGiftCard { get; set; }

    /// <summary>Custom or preset gift card amount in USD when <see cref="IsGiftCard"/> is true.</summary>
    public decimal? GiftCardAmountUsd { get; set; }

    /// <summary>Custom or preset gift card amount in AZN when <see cref="IsGiftCard"/> is true.</summary>
    public decimal? GiftCardAmountAzn { get; set; }

    /// <summary>Ordered quantity between 1 and 20.</summary>
    [Range(1, 20, ErrorMessage = "Quantity must be between 1 and 20.")]
    public int Quantity { get; set; } = 1;

    /// <summary>Optional kitchen or gift message note.</summary>
    [MaxLength(300, ErrorMessage = "Note cannot exceed 300 characters.")]
    public string? Note { get; set; }

    /// <summary>Optional selected doneness option identifier.</summary>
    public int? DonenessOptionId { get; set; }

    /// <summary>Optional selected complimentary side option identifier.</summary>
    public int? SideOptionId { get; set; }

    /// <summary>Parent cart navigation.</summary>
    public Cart? Cart { get; set; }

    /// <summary>Selected menu item navigation.</summary>
    public MenuItem? MenuItem { get; set; }

    /// <summary>Selected doneness option navigation.</summary>
    public MenuItemOption? DonenessOption { get; set; }

    /// <summary>Selected side option navigation.</summary>
    public MenuItemOption? SideOption { get; set; }

    /// <summary>Selected paid add-on options for this cart item.</summary>
    public ICollection<CartItemOption> AddOnOptions { get; set; } = new List<CartItemOption>();
}
