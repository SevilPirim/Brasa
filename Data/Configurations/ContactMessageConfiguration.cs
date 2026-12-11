// File: Data/Configurations/ContactMessageConfiguration.cs
using Brasa.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Brasa.Data.Configurations;

/// <summary>
/// Fluent configuration for <see cref="ContactMessage"/>.
/// </summary>
public class ContactMessageConfiguration : BaseEntityConfiguration<ContactMessage>
{
    /// <inheritdoc />
    protected override void ConfigureEntity(EntityTypeBuilder<ContactMessage> builder)
    {
        builder.ToTable("ContactMessages");

        builder.Property(c => c.Name)
            .IsRequired()
            .HasMaxLength(120);

        builder.Property(c => c.Contact)
            .IsRequired()
            .HasMaxLength(160);

        builder.Property(c => c.Subject)
            .IsRequired()
            .HasMaxLength(160);

        builder.Property(c => c.Message)
            .IsRequired()
            .HasMaxLength(2000);

        builder.Property(c => c.IsRead)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(c => c.ReadAtUtc)
            .IsRequired(false);

        builder.Property(c => c.Language)
            .HasConversion<string>()
            .HasMaxLength(8)
            .IsRequired();

        builder.HasIndex(c => new { c.IsRead, c.CreatedAtUtc })
            .HasDatabaseName("IX_ContactMessages_IsRead_CreatedAtUtc");
    }
}
