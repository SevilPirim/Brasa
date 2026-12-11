// File: Data/Configurations/NewsletterSubscriberConfiguration.cs
using Brasa.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Brasa.Data.Configurations;

/// <summary>
/// Fluent configuration for <see cref="NewsletterSubscriber"/>.
/// </summary>
public class NewsletterSubscriberConfiguration : BaseEntityConfiguration<NewsletterSubscriber>
{
    /// <inheritdoc />
    protected override void ConfigureEntity(EntityTypeBuilder<NewsletterSubscriber> builder)
    {
        builder.ToTable("NewsletterSubscribers");

        // Enforce case-insensitive uniqueness on email regardless of database-level collation settings.
        builder.Property(s => s.Email)
            .IsRequired()
            .HasMaxLength(160)
            .UseCollation("SQL_Latin1_General_CP1_CI_AS");

        builder.Property(s => s.HasFirstVisitFreeDessert)
            .IsRequired()
            .HasDefaultValue(true)
            .HasSentinel(true);

        builder.Property(s => s.FreeDessertRedeemed)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(s => s.FreeDessertCode)
            .HasMaxLength(20);

        builder.Property(s => s.Language)
            .HasConversion<string>()
            .HasMaxLength(8)
            .IsRequired();

        builder.Property(s => s.SubscribedAtUtc)
            .IsRequired();

        builder.Property(s => s.IsActive)
            .IsRequired()
            .HasDefaultValue(true)
            .HasSentinel(true);

        builder.HasIndex(s => s.Email)
            .IsUnique()
            .HasDatabaseName("IX_NewsletterSubscribers_Email");

        builder.HasIndex(s => s.FreeDessertCode)
            .IsUnique()
            .HasFilter("[FreeDessertCode] IS NOT NULL")
            .HasDatabaseName("IX_NewsletterSubscribers_FreeDessertCode");
    }
}
