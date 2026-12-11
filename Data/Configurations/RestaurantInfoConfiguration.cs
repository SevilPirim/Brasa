// File: Data/Configurations/RestaurantInfoConfiguration.cs
using Brasa.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Brasa.Data.Configurations;

/// <summary>
/// Fluent configuration for <see cref="RestaurantInfo"/>.
/// </summary>
public class RestaurantInfoConfiguration : BaseEntityConfiguration<RestaurantInfo>
{
    /// <inheritdoc />
    protected override void ConfigureEntity(EntityTypeBuilder<RestaurantInfo> builder)
    {
        builder.ToTable("RestaurantInfos");

        builder.Property(r => r.BrandName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(r => r.AddressEn)
            .IsRequired()
            .HasMaxLength(240);

        builder.Property(r => r.AddressAz)
            .IsRequired()
            .HasMaxLength(240);

        builder.Property(r => r.Phone)
            .IsRequired()
            .HasMaxLength(40);

        builder.Property(r => r.Email)
            .IsRequired()
            .HasMaxLength(160);

        builder.Property(r => r.WorkingHoursEn)
            .IsRequired()
            .HasMaxLength(240);

        builder.Property(r => r.WorkingHoursAz)
            .IsRequired()
            .HasMaxLength(240);

        builder.Property(r => r.OpeningTime)
            .HasColumnType("time")
            .IsRequired();

        builder.Property(r => r.KitchenClosingTime)
            .HasColumnType("time")
            .IsRequired();

        builder.Property(r => r.ClosingTime)
            .HasColumnType("time")
            .IsRequired();

        builder.Property(r => r.Latitude)
            .HasPrecision(9, 6)
            .IsRequired();

        builder.Property(r => r.Longitude)
            .HasPrecision(9, 6)
            .IsRequired();

        builder.Property(r => r.MapZoom)
            .IsRequired();

        builder.Property(r => r.InstagramUrl)
            .HasMaxLength(300);

        builder.Property(r => r.TaglineEn)
            .HasMaxLength(300);

        builder.Property(r => r.TaglineAz)
            .HasMaxLength(300);
    }
}
