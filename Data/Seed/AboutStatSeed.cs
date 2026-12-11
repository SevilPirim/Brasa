// File: Data/Seed/AboutStatSeed.cs
using Brasa.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Brasa.Data.Seed;

/// <summary>
/// Seeds the four bilingual highlight statistic cards displayed in the About section.
/// </summary>
public static class AboutStatSeed
{
    /// <summary>
    /// Applies fixed <see cref="AboutStat"/> seed rows to the EF Core model builder.
    /// </summary>
    public static void Seed(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AboutStat>().HasData(
            new AboutStat
            {
                Id = 1,
                AboutSectionId = 1,
                Value = "12",
                LabelEn = "Years tending the hearth",
                LabelAz = "Ocaq başında təcrübə",
                UnitEn = "years",
                UnitAz = "il",
                SortOrder = 1,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            },
            new AboutStat
            {
                Id = 2,
                AboutSectionId = 1,
                Value = "66",
                LabelEn = "Counter, hall & terrace seats",
                LabelAz = "Tezgah, zal və terras yerləri",
                UnitEn = "seats",
                UnitAz = "yer",
                SortOrder = 2,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            },
            new AboutStat
            {
                Id = 3,
                AboutSectionId = 1,
                Value = "14,000",
                LabelEn = "Hours of seasoned oak burn",
                LabelAz = "Saatlıq palıd kömürü yanışı",
                UnitEn = "hours",
                UnitAz = "saat",
                SortOrder = 3,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            },
            new AboutStat
            {
                Id = 4,
                AboutSectionId = 1,
                Value = "450°C",
                LabelEn = "Peak hardwood coal bed",
                LabelAz = "Maksimum köz temperaturu",
                UnitEn = "oak & applewood",
                UnitAz = "palıd və alma ağacı",
                SortOrder = 4,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            });
    }
}
