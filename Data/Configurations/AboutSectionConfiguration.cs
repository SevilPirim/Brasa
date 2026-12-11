// File: Data/Configurations/AboutSectionConfiguration.cs
using Brasa.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Brasa.Data.Configurations;

/// <summary>
/// Fluent configuration for <see cref="AboutSection"/>.
/// </summary>
public class AboutSectionConfiguration : BaseEntityConfiguration<AboutSection>
{
    /// <inheritdoc />
    protected override void ConfigureEntity(EntityTypeBuilder<AboutSection> builder)
    {
        builder.ToTable("AboutSections");

        builder.Property(a => a.TitleEn).IsRequired().HasMaxLength(160);
        builder.Property(a => a.TitleAz).IsRequired().HasMaxLength(160);
        builder.Property(a => a.SubtitleEn).HasMaxLength(240);
        builder.Property(a => a.SubtitleAz).HasMaxLength(240);

        builder.Property(a => a.StoryParagraph1En).IsRequired().HasMaxLength(1500);
        builder.Property(a => a.StoryParagraph1Az).IsRequired().HasMaxLength(1500);
        builder.Property(a => a.StoryParagraph2En).IsRequired().HasMaxLength(1500);
        builder.Property(a => a.StoryParagraph2Az).IsRequired().HasMaxLength(1500);
        builder.Property(a => a.StoryParagraph3En).IsRequired().HasMaxLength(1500);
        builder.Property(a => a.StoryParagraph3Az).IsRequired().HasMaxLength(1500);

        builder.Property(a => a.PhilosophyEn).IsRequired().HasMaxLength(1000);
        builder.Property(a => a.PhilosophyAz).IsRequired().HasMaxLength(1000);

        builder.Property(a => a.ChefName).IsRequired().HasMaxLength(120);
        builder.Property(a => a.ChefRoleEn).IsRequired().HasMaxLength(120);
        builder.Property(a => a.ChefRoleAz).IsRequired().HasMaxLength(120);
        builder.Property(a => a.ChefQuoteEn).IsRequired().HasMaxLength(600);
        builder.Property(a => a.ChefQuoteAz).IsRequired().HasMaxLength(600);

        builder.Property(a => a.PrimaryImageUrl).IsRequired().HasMaxLength(500);
        builder.Property(a => a.SecondaryImageUrl).HasMaxLength(500);
        builder.Property(a => a.ChefImageUrl).HasMaxLength(500);
    }
}
