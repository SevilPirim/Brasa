// File: Data/Configurations/AboutStatConfiguration.cs
using Brasa.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Brasa.Data.Configurations;

/// <summary>
/// Fluent configuration for <see cref="AboutStat"/>.
/// </summary>
public class AboutStatConfiguration : BaseEntityConfiguration<AboutStat>
{
    /// <inheritdoc />
    protected override void ConfigureEntity(EntityTypeBuilder<AboutStat> builder)
    {
        builder.ToTable("AboutStats");

        builder.Property(s => s.Value)
            .IsRequired()
            .HasMaxLength(40);

        builder.Property(s => s.LabelEn)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(s => s.LabelAz)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(s => s.UnitEn)
            .HasMaxLength(40);

        builder.Property(s => s.UnitAz)
            .HasMaxLength(40);

        builder.Property(s => s.SortOrder)
            .IsRequired();

        // Cascade from AboutSection because stat cards belong directly to the parent CMS section.
        builder.HasOne(s => s.AboutSection)
            .WithMany(a => a.Stats)
            .HasForeignKey(s => s.AboutSectionId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(s => new { s.AboutSectionId, s.SortOrder })
            .HasDatabaseName("IX_AboutStats_AboutSectionId_SortOrder");
    }
}
