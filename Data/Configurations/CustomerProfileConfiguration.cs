// File: Data/Configurations/CustomerProfileConfiguration.cs
using Brasa.Domain.Entities;
using Brasa.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Brasa.Data.Configurations;

/// <summary>
/// Fluent configuration for <see cref="CustomerProfile"/>.
/// </summary>
public class CustomerProfileConfiguration : IEntityTypeConfiguration<CustomerProfile>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<CustomerProfile> builder)
    {
        builder.ToTable("CustomerProfiles", t =>
        {
            t.HasCheckConstraint("CK_CustomerProfiles_DefaultLanguage", "[DefaultLanguage] IN ('En','Az')");
        });

        builder.Property(cp => cp.Phone)
            .HasMaxLength(32);

        builder.Property(cp => cp.DefaultLanguage)
            .HasConversion<string>()
            .HasMaxLength(8)
            .IsRequired()
            .HasDefaultValue(Language.En);

        builder.Property(cp => cp.MarketingOptIn)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(cp => cp.Notes)
            .HasMaxLength(500);

        builder.HasOne(cp => cp.User)
            .WithOne(u => u.CustomerProfile)
            .HasForeignKey<CustomerProfile>(cp => cp.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(cp => cp.UserId)
            .IsUnique()
            .HasDatabaseName("IX_CustomerProfiles_UserId");
    }
}
