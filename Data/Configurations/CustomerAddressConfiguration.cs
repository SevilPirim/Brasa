// File: Data/Configurations/CustomerAddressConfiguration.cs
using Brasa.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Brasa.Data.Configurations;

/// <summary>
/// Fluent configuration for <see cref="CustomerAddress"/>.
/// </summary>
public class CustomerAddressConfiguration : IEntityTypeConfiguration<CustomerAddress>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<CustomerAddress> builder)
    {
        builder.ToTable("CustomerAddresses");

        builder.Property(a => a.Label)
            .IsRequired()
            .HasMaxLength(60);

        builder.Property(a => a.Line1)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(a => a.Line2)
            .HasMaxLength(200);

        builder.Property(a => a.Instructions)
            .HasMaxLength(300);

        builder.Property(a => a.Latitude)
            .HasPrecision(9, 6);

        builder.Property(a => a.Longitude)
            .HasPrecision(9, 6);

        builder.Property(a => a.IsDefault)
            .IsRequired()
            .HasDefaultValue(false);

        builder.HasOne(a => a.CustomerProfile)
            .WithMany(cp => cp.Addresses)
            .HasForeignKey(a => a.CustomerProfileId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(a => new { a.CustomerProfileId, a.IsDefault })
            .HasDatabaseName("IX_CustomerAddresses_CustomerProfileId_IsDefault");
    }
}
