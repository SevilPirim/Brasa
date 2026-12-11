// File: Data/Seed/MenuItemOptionSeed.cs
using Brasa.Domain.Entities;
using Brasa.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Brasa.Data.Seed;

/// <summary>
/// Seeds all customization options (Doneness, Side, and AddOn).
/// </summary>
public static class MenuItemOptionSeed
{
    /// <summary>
    /// Applies fixed <see cref="MenuItemOption"/> seed rows to the EF Core model builder.
    /// </summary>
    public static void Seed(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<MenuItemOption>().HasData(
            new MenuItemOption
            {
                Id = 1,
                Code = "doneness-rare",
                NameEn = "Rare",
                NameAz = "Az bişmiş (Rare)",
                OptionType = OptionType.Doneness,
                Applicability = OptionApplicability.Meat,
                ExtraPriceUsd = 0.00m,
                ExtraPriceAzn = 0.00m,
                IsRequired = true,
                IsAvailable = true,
                SortOrder = 1,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            },
            new MenuItemOption
            {
                Id = 2,
                Code = "doneness-medium-rare",
                NameEn = "Medium rare",
                NameAz = "Orta-az bişmiş (Medium rare)",
                OptionType = OptionType.Doneness,
                Applicability = OptionApplicability.Meat,
                ExtraPriceUsd = 0.00m,
                ExtraPriceAzn = 0.00m,
                IsRequired = true,
                IsAvailable = true,
                SortOrder = 2,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            },
            new MenuItemOption
            {
                Id = 3,
                Code = "doneness-medium",
                NameEn = "Medium",
                NameAz = "Orta bişmiş (Medium)",
                OptionType = OptionType.Doneness,
                Applicability = OptionApplicability.Meat,
                ExtraPriceUsd = 0.00m,
                ExtraPriceAzn = 0.00m,
                IsRequired = true,
                IsAvailable = true,
                SortOrder = 3,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            },
            new MenuItemOption
            {
                Id = 4,
                Code = "doneness-medium-well",
                NameEn = "Medium well",
                NameAz = "Orta-yaxşı bişmiş (Medium well)",
                OptionType = OptionType.Doneness,
                Applicability = OptionApplicability.Meat,
                ExtraPriceUsd = 0.00m,
                ExtraPriceAzn = 0.00m,
                IsRequired = true,
                IsAvailable = true,
                SortOrder = 4,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            },
            new MenuItemOption
            {
                Id = 5,
                Code = "side-herb-fries",
                NameEn = "Herb fries",
                NameAz = "Ədviyyatlı kartof fri",
                OptionType = OptionType.Side,
                Applicability = OptionApplicability.Side,
                ExtraPriceUsd = 0.00m,
                ExtraPriceAzn = 0.00m,
                IsRequired = true,
                IsAvailable = true,
                SortOrder = 1,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            },
            new MenuItemOption
            {
                Id = 6,
                Code = "side-charred-greens",
                NameEn = "Charred greens",
                NameAz = "Közdə qızardılmış göyərtilər",
                OptionType = OptionType.Side,
                Applicability = OptionApplicability.Side,
                ExtraPriceUsd = 0.00m,
                ExtraPriceAzn = 0.00m,
                IsRequired = true,
                IsAvailable = true,
                SortOrder = 2,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            },
            new MenuItemOption
            {
                Id = 7,
                Code = "side-smoked-mash",
                NameEn = "Smoked mash",
                NameAz = "Tüstülü kartof püresi",
                OptionType = OptionType.Side,
                Applicability = OptionApplicability.Side,
                ExtraPriceUsd = 0.00m,
                ExtraPriceAzn = 0.00m,
                IsRequired = true,
                IsAvailable = true,
                SortOrder = 3,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            },
            new MenuItemOption
            {
                Id = 8,
                Code = "addon-bone-marrow-butter",
                NameEn = "Bone-marrow butter",
                NameAz = "Sümük iliyi yağı",
                OptionType = OptionType.AddOn,
                Applicability = OptionApplicability.Meat,
                ExtraPriceUsd = 4.00m,
                ExtraPriceAzn = 7.00m,
                IsRequired = false,
                IsAvailable = true,
                SortOrder = 1,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            },
            new MenuItemOption
            {
                Id = 9,
                Code = "addon-extra-burrata",
                NameEn = "Extra burrata",
                NameAz = "Əlavə burrata pendiri",
                OptionType = OptionType.AddOn,
                Applicability = OptionApplicability.Pizza,
                ExtraPriceUsd = 5.00m,
                ExtraPriceAzn = 8.00m,
                IsRequired = false,
                IsAvailable = true,
                SortOrder = 2,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            },
            new MenuItemOption
            {
                Id = 10,
                Code = "addon-extra-chimichurri",
                NameEn = "Extra chimichurri",
                NameAz = "Əlavə çimiçurri sousu",
                OptionType = OptionType.AddOn,
                Applicability = OptionApplicability.Meat,
                ExtraPriceUsd = 2.00m,
                ExtraPriceAzn = 3.00m,
                IsRequired = false,
                IsAvailable = true,
                SortOrder = 3,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            });
    }
}
