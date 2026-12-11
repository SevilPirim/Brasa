// File: Domain/Entities/CartItemOption.cs
using System.ComponentModel.DataAnnotations;

namespace Brasa.Domain.Entities;

/// <summary>
/// Join entity linking a <see cref="CartItem"/> to a selected paid add-on <see cref="MenuItemOption"/>.
/// </summary>
public class CartItemOption
{
    /// <summary>Primary surrogate identifier.</summary>
    [Key]
    public int Id { get; set; }

    /// <summary>Parent cart item foreign key.</summary>
    public int CartItemId { get; set; }

    /// <summary>Selected menu item option foreign key.</summary>
    public int MenuItemOptionId { get; set; }

    /// <summary>Parent cart item navigation.</summary>
    public CartItem? CartItem { get; set; }

    /// <summary>Selected menu item option navigation.</summary>
    public MenuItemOption? MenuItemOption { get; set; }
}
