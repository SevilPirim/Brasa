// File: Domain/Entities/Cart.cs
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Brasa.Domain.Enums;

namespace Brasa.Domain.Entities;

/// <summary>
/// Persistent shopping cart bound either to an authenticated customer or an anonymous X-Cart-Token GUID.
/// </summary>
public class Cart
{
    /// <summary>Primary surrogate identifier.</summary>
    [Key]
    public int Id { get; set; }

    /// <summary>Optional registered customer owner when authenticated.</summary>
    public int? CustomerUserId { get; set; }

    /// <summary>Anonymous guest cart identifier passed via X-Cart-Token.</summary>
    public Guid? AnonymousToken { get; set; }

    /// <summary>Active display language of the cart.</summary>
    public Language Language { get; set; } = Language.En;

    /// <summary>Current lifecycle status of the cart.</summary>
    public CartStatus Status { get; set; } = CartStatus.Active;

    /// <summary>Selected fulfillment type for pricing and checkout rules.</summary>
    public OrderType OrderType { get; set; } = OrderType.Delivery;

    /// <summary>Selected gratuity percentage (0, 10, or 15).</summary>
    [Range(0, 15, ErrorMessage = "TipPercent must be 0, 10, or 15.")]
    public int TipPercent { get; set; }

    /// <summary>UTC timestamp when the cart was last modified.</summary>
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>Optional registered customer navigation.</summary>
    public ApplicationUser? CustomerUser { get; set; }

    /// <summary>Line items currently stored in this cart.</summary>
    public ICollection<CartItem> Items { get; set; } = new List<CartItem>();
}
