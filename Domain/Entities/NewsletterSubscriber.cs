// File: Domain/Entities/NewsletterSubscriber.cs
using System;
using System.ComponentModel.DataAnnotations;
using Brasa.Domain.Enums;

namespace Brasa.Domain.Entities;

/// <summary>
/// Newsletter mailing-list subscriber with first-visit complimentary dessert perk tracking.
/// </summary>
public class NewsletterSubscriber : BaseEntity
{
    /// <summary>Unique subscriber email address (stored normalized).</summary>
    [Required(ErrorMessage = "Email address is required.")]
    [EmailAddress(ErrorMessage = "Please provide a valid email address.")]
    [MaxLength(160, ErrorMessage = "Email address cannot exceed 160 characters.")]
    public string Email { get; set; } = string.Empty;

    /// <summary>Flag indicating entitlement to the first-visit complimentary dessert.</summary>
    public bool HasFirstVisitFreeDessert { get; set; } = true;

    /// <summary>Whether the first-visit complimentary dessert perk has already been redeemed.</summary>
    public bool FreeDessertRedeemed { get; set; }

    /// <summary>Optional voucher code issued for the first-visit complimentary dessert.</summary>
    [MaxLength(20, ErrorMessage = "Voucher code cannot exceed 20 characters.")]
    public string? FreeDessertCode { get; set; }

    /// <summary>Preferred language for newsletter communications.</summary>
    public Language Language { get; set; } = Language.En;

    /// <summary>UTC timestamp when the guest subscribed.</summary>
    public DateTime SubscribedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>Whether the subscription is currently active.</summary>
    public bool IsActive { get; set; } = true;
}
