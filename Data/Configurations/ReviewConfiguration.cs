// File: Data/Configurations/ReviewConfiguration.cs
using Brasa.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Brasa.Data.Configurations;

/// <summary>
/// Fluent configuration for <see cref="Review"/>.
/// </summary>
public class ReviewConfiguration : BaseEntityConfiguration<Review>
{
    /// <inheritdoc />
    protected override void ConfigureEntity(EntityTypeBuilder<Review> builder)
    {
        builder.ToTable("Reviews", t =>
        {
            t.HasCheckConstraint("CK_Reviews_Rating_Range", "[Rating] BETWEEN 1 AND 5");
        });

        builder.Property(r => r.AuthorName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(r => r.Rating)
            .IsRequired();

        builder.Property(r => r.Comment)
            .IsRequired()
            .HasMaxLength(1000);

        builder.Property(r => r.CommentEn)
            .HasMaxLength(1000);

        builder.Property(r => r.CommentAz)
            .HasMaxLength(1000);

        builder.Property(r => r.VisitDate)
            .HasColumnType("date")
            .IsRequired();

        builder.Property(r => r.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(r => r.Language)
            .HasConversion<string>()
            .HasMaxLength(8)
            .IsRequired();

        builder.Property(r => r.IsFeatured)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(r => r.ModerationNote)
            .HasMaxLength(400);

        builder.Property(r => r.CustomerUserId)
            .IsRequired(false);

        builder.Property(r => r.EditedAtUtc)
            .HasColumnType("datetime2(3)")
            .IsRequired(false);

        builder.Property(r => r.AdminNote)
            .HasMaxLength(400);

        builder.Property(r => r.IsDeleted)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(r => r.DeletedAtUtc)
            .IsRequired(false);

        builder.HasOne(r => r.CustomerUser)
            .WithMany(u => u.Reviews)
            .HasForeignKey(r => r.CustomerUserId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.NoAction);

        // Global soft-delete filter excludes soft-deleted reviews from standard queries.
        builder.HasQueryFilter(r => !r.IsDeleted);

        builder.HasIndex(r => new { r.Status, r.CreatedAtUtc })
            .HasDatabaseName("IX_Reviews_Status_CreatedAtUtc");

        builder.HasIndex(r => r.CustomerUserId)
            .HasDatabaseName("IX_Reviews_CustomerUserId");
    }
}
