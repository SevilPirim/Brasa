// File: Domain/Entities/ApplicationUser.cs
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Brasa.Domain.Enums;
using Microsoft.AspNetCore.Identity;

namespace Brasa.Domain.Entities;

/// <summary>
/// ASP.NET Core Identity user representing SuperAdmin, Admin, and Customer accounts.
/// Replaces the legacy AdminUser table while supporting full customer workflows.
/// </summary>
public class ApplicationUser : IdentityUser<int>
{
    /// <summary>Display or legal full name of the account holder.</summary>
    [Required(ErrorMessage = "Full name is required.")]
    [MaxLength(120, ErrorMessage = "Full name cannot exceed 120 characters.")]
    public string FullName { get; set; } = string.Empty;

    /// <summary>Preferred interface and communication language.</summary>
    public Language Language { get; set; } = Language.En;

    /// <summary>Whether the account is enabled to authenticate.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>UTC timestamp when the account was created.</summary>
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>UTC timestamp of the most recent successful sign-in, if any.</summary>
    public DateTime? LastLoginUtc { get; set; }

    /// <summary>Optional profile avatar URL.</summary>
    [MaxLength(500, ErrorMessage = "Avatar URL cannot exceed 500 characters.")]
    public string? AvatarUrl { get; set; }

    /// <summary>Issued refresh tokens belonging to this user.</summary>
    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();

    /// <summary>Optional 1:1 customer profile metadata.</summary>
    public CustomerProfile? CustomerProfile { get; set; }

    /// <summary>Shopping carts associated with this user.</summary>
    public ICollection<Cart> Carts { get; set; } = new List<Cart>();

    /// <summary>Reservations placed by this customer account.</summary>
    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();

    /// <summary>Orders placed by this customer account.</summary>
    public ICollection<Order> Orders { get; set; } = new List<Order>();

    /// <summary>Guest reviews authored by this customer account.</summary>
    public ICollection<Review> Reviews { get; set; } = new List<Review>();

    /// <summary>Replies written by this user on guest reviews.</summary>
    public ICollection<ReviewReply> ReviewReplies { get; set; } = new List<ReviewReply>();
}
