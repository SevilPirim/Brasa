// File: Data/Seed/MenuCategorySeed.cs
using Brasa.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Brasa.Data.Seed;

/// <summary>
/// Seeds the five canonical BRASA menu categories.
/// </summary>
public static class MenuCategorySeed
{
    /// <summary>
    /// Applies fixed <see cref="MenuCategory"/> seed rows to the EF Core model builder.
    /// </summary>
    public static void Seed(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<MenuCategory>().HasData(
            new MenuCategory
            {
                Id = 1,
                Slug = "starters",
                NameEn = "Starters",
                NameAz = "Başlanğıclar",
                DescriptionEn = "Cold and ember-kissed small plates crafted to awaken the palate before the hearth.",
                DescriptionAz = "Ocaq təamlarından öncə damağı oyadan soyuq və közdə bişmiş zərif qəlyanaltılar.",
                IconKey = "flame-spark",
                SortOrder = 1,
                IsActive = true,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            },
            new MenuCategory
            {
                Id = 2,
                Slug = "from-the-fire",
                NameEn = "From the fire",
                NameAz = "Odun atəşindən",
                DescriptionEn = "Dry-aged cuts, slow-braised meats, and blistered wood-fired breads straight from live oak coals.",
                DescriptionAz = "Canlı palıd kömürü üzərində bişirilmiş xüsusi ət kəsimləri, yavaş bişmiş təamlar və odun sobası çörəkləri.",
                IconKey = "hearth-fire",
                SortOrder = 2,
                IsActive = true,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            },
            new MenuCategory
            {
                Id = 3,
                Slug = "sea",
                NameEn = "Sea",
                NameAz = "Dənizdən",
                DescriptionEn = "Line-caught fish and shellfish finished over smoking cedar planks and glowing hardwood embers.",
                DescriptionAz = "Tüstülənən sidr taxtası və köz üzərində bişirilmiş təzə balıq və dəniz məhsulları.",
                IconKey = "sea-wave",
                SortOrder = 3,
                IsActive = true,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            },
            new MenuCategory
            {
                Id = 4,
                Slug = "desserts",
                NameEn = "Desserts",
                NameAz = "Şirniyyatlar",
                DescriptionEn = "Smoked chocolate, caramelized orchard fruit, and warm hearth-finished desserts.",
                DescriptionAz = "Tüstülənmiş şokolad, közdə karamelləşdirilmiş meyvələr və isti ocaq desertləri.",
                IconKey = "ember-sweet",
                SortOrder = 4,
                IsActive = true,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            },
            new MenuCategory
            {
                Id = 5,
                Slug = "drinks",
                NameEn = "Drinks",
                NameAz = "İçkilər",
                DescriptionEn = "Oak-smoked cocktails, charred citrus pours, and vibrant zero-proof botanical coolers.",
                DescriptionAz = "Palıd tüstüsü ilə hazırlanmış kokteyllər, kömürdə qızardılmış sitrus içkiləri və təravətli alkoqolsuz qarışımlar.",
                IconKey = "smoked-glass",
                SortOrder = 5,
                IsActive = true,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            });
    }
}
