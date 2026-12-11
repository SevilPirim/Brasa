// File: Data/Configurations/AppSettingConfiguration.cs
using Brasa.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Brasa.Data.Configurations;

/// <summary>
/// Fluent configuration for <see cref="AppSetting"/>.
/// </summary>
public class AppSettingConfiguration : BaseEntityConfiguration<AppSetting>
{
    /// <inheritdoc />
    protected override void ConfigureEntity(EntityTypeBuilder<AppSetting> builder)
    {
        builder.ToTable("AppSettings");

        builder.Property(s => s.Key)
            .IsRequired()
            .HasMaxLength(80);

        builder.Property(s => s.Value)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(s => s.DescriptionEn)
            .HasMaxLength(240);

        builder.Property(s => s.DescriptionAz)
            .HasMaxLength(240);

        builder.Property(s => s.ValueType)
            .IsRequired()
            .HasMaxLength(40);

        builder.HasIndex(s => s.Key)
            .IsUnique()
            .HasDatabaseName("IX_AppSettings_Key");
    }
}
