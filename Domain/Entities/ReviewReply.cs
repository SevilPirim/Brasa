// File: Domain/Entities/ReviewReply.cs
using System;
using System.ComponentModel.DataAnnotations;
using Brasa.Domain.Enums;

namespace Brasa.Domain.Entities;

/// <summary>
/// Reply thread entry under a guest <see cref="Review"/>, either from a customer or an official BRASA staff member.
/// </summary>
public class ReviewReply
{
    /// <summary>Primary surrogate identifier.</summary>
    [Key]
    public int Id { get; set; }

    /// <summary>Parent review foreign key.</summary>
    public int ReviewId { get; set; }

    /// <summary>Author user foreign key.</summary>
    public int AuthorUserId { get; set; }

    /// <summary>Captured role label of the author when posted (e.g., SuperAdmin, Admin, Customer).</summary>
    [Required(ErrorMessage = "AuthorRole is required.")]
    [MaxLength(40, ErrorMessage = "AuthorRole cannot exceed 40 characters.")]
    public string AuthorRole { get; set; } = string.Empty;

    /// <summary>True when written by an Admin or SuperAdmin as an official restaurant response.</summary>
    public bool IsOfficial { get; set; }

    /// <summary>Reply text content.</summary>
    [Required(ErrorMessage = "Reply body is required.")]
    [MaxLength(1000, ErrorMessage = "Reply body cannot exceed 1000 characters.")]
    public string Body { get; set; } = string.Empty;

    /// <summary>Moderation status of this reply.</summary>
    public ReviewStatus Status { get; set; } = ReviewStatus.Pending;

    /// <summary>Soft-delete flag used by the global EF Core query filter.</summary>
    public bool IsDeleted { get; set; }

    /// <summary>UTC timestamp when the reply was created.</summary>
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>Parent review navigation.</summary>
    public Review? Review { get; set; }

    /// <summary>Author user navigation.</summary>
    public ApplicationUser? AuthorUser { get; set; }
}
