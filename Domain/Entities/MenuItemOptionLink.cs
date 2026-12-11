// File: Domain/Entities/MenuItemOptionLink.cs
using System.ComponentModel.DataAnnotations;

namespace Brasa.Domain.Entities;

/// <summary>
/// Explicit many-to-many join entity associating a <see cref="MenuItem"/> with a <see cref="MenuItemOption"/>.
/// </summary>
public class MenuItemOptionLink : BaseEntity
{
    /// <summary>Foreign key to the menu item.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Menu item ID is required.")]
    public int MenuItemId { get; set; }

    /// <summary>Foreign key to the menu item option.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Menu item option ID is required.")]
    public int MenuItemOptionId { get; set; }

    /// <summary>Per-item override ordering index.</summary>
    [Range(0, 1000, ErrorMessage = "Sort order must be between 0 and 1000.")]
    public int SortOrder { get; set; }

    /// <summary>Whether this option is selected by default when opening the dish modal.</summary>
    public bool IsDefault { get; set; }

    /// <summary>Menu item navigation.</summary>
    public MenuItem? MenuItem { get; set; }

    /// <summary>Menu item option navigation.</summary>
    public MenuItemOption? MenuItemOption { get; set; }
}
