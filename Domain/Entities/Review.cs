// File: Domain/Entities/Review.cs
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Brasa.Domain.Enums;

namespace Brasa.Domain.Entities;

/// <summary>
/// Guest review submitted publicly and moderated by staff before publication.
/// </summary>
public class Review : BaseEntity, ISoftDeletable
{
    /// <summary>Reviewer display name.</summary>
    [Required(ErrorMessage = "Author name is required.")]
    [MaxLength(100, ErrorMessage = "Author name cannot exceed 100 characters.")]
    public string AuthorName { get; set; } = string.Empty;

    /// <summary>Star rating from 1 to 5.</summary>
    [Range(1, 5, ErrorMessage = "Rating must be between 1 and 5 stars.")]
    public int Rating { get; set; }

    /// <summary>Guest review text (primary submitted text).</summary>
    [Required(ErrorMessage = "Review comment is required.")]
    [MaxLength(1000, ErrorMessage = "Review comment cannot exceed 1000 characters.")]
    public string Comment { get; set; } = string.Empty;

    /// <summary>Optional English translation or display copy of the review comment.</summary>
    [MaxLength(1000, ErrorMessage = "English review comment cannot exceed 1000 characters.")]
    public string? CommentEn { get; set; }

    /// <summary>Optional Azerbaijani translation or display copy of the review comment.</summary>
    [MaxLength(1000, ErrorMessage = "Azerbaijani review comment cannot exceed 1000 characters.")]
    public string? CommentAz { get; set; }

    /// <summary>Date of the guest's dining experience.</summary>
    [Column(TypeName = "date")]
    public DateOnly VisitDate { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow);

    /// <summary>Moderation status; only Approved reviews appear publicly.</summary>
    public ReviewStatus Status { get; set; } = ReviewStatus.Pending;

    /// <summary>Language in which the review was written.</summary>
    public Language Language { get; set; } = Language.En;

    /// <summary>Whether the approved review is pinned or highlighted on the home page.</summary>
    public bool IsFeatured { get; set; }

    /// <summary>Optional internal moderation note.</summary>
    [MaxLength(400, ErrorMessage = "Moderation note cannot exceed 400 characters.")]
    public string? ModerationNote { get; set; }

    /// <summary>Optional registered customer user identifier when authored by an authenticated guest.</summary>
    public int? CustomerUserId { get; set; }

    /// <summary>UTC timestamp when the author last edited this review.</summary>
    public DateTime? EditedAtUtc { get; set; }

    /// <summary>Optional administrator note visible in moderation workflows.</summary>
    [MaxLength(400, ErrorMessage = "Admin note cannot exceed 400 characters.")]
    public string? AdminNote { get; set; }

    /// <summary>Soft-delete flag used by the global EF Core query filter.</summary>
    public bool IsDeleted { get; set; }

    /// <summary>UTC timestamp when this review was soft-deleted.</summary>
    public DateTime? DeletedAtUtc { get; set; }

    /// <summary>Optional registered customer navigation.</summary>
    public ApplicationUser? CustomerUser { get; set; }

    /// <summary>Customer and official staff replies attached to this review.</summary>
    public ICollection<ReviewReply> Replies { get; set; } = new List<ReviewReply>();

    /// <summary>Gets the localized review comment, falling back to <see cref="Comment"/> when no translation exists.</summary>
    public string GetComment(Language language) =>
        language == Language.Az
            ? (!string.IsNullOrWhiteSpace(CommentAz) ? CommentAz : Comment)
            : (!string.IsNullOrWhiteSpace(CommentEn) ? CommentEn : Comment);
}
