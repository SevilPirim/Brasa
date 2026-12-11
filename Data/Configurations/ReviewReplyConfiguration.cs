// File: Data/Configurations/ReviewReplyConfiguration.cs
using Brasa.Domain.Entities;
using Brasa.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Brasa.Data.Configurations;

/// <summary>
/// Fluent configuration for <see cref="ReviewReply"/>.
/// </summary>
public class ReviewReplyConfiguration : IEntityTypeConfiguration<ReviewReply>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ReviewReply> builder)
    {
        builder.ToTable("ReviewReplies");

        builder.Property(rr => rr.AuthorRole)
            .IsRequired()
            .HasMaxLength(40);

        builder.Property(rr => rr.IsOfficial)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(rr => rr.Body)
            .IsRequired()
            .HasMaxLength(1000);

        builder.Property(rr => rr.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired()
            .HasDefaultValue(ReviewStatus.Pending);

        builder.Property(rr => rr.IsDeleted)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(rr => rr.CreatedAtUtc)
            .HasColumnType("datetime2(3)")
            .IsRequired();

        builder.HasOne(rr => rr.Review)
            .WithMany(r => r.Replies)
            .HasForeignKey(rr => rr.ReviewId)
            .OnDelete(DeleteBehavior.Cascade);

        // NoAction avoids SQL Server cascade cycles between AspNetUsers, Reviews, and ReviewReplies.
        builder.HasOne(rr => rr.AuthorUser)
            .WithMany(u => u.ReviewReplies)
            .HasForeignKey(rr => rr.AuthorUserId)
            .OnDelete(DeleteBehavior.NoAction);

        // Match Review's soft-delete filter so required-navigation queries remain consistent.
        builder.HasQueryFilter(rr => !rr.IsDeleted && !rr.Review!.IsDeleted);

        builder.HasIndex(rr => new { rr.ReviewId, rr.Status })
            .HasDatabaseName("IX_ReviewReplies_ReviewId_Status");
    }
}
