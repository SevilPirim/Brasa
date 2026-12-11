// File: Data/Seed/AboutSectionSeed.cs
using Brasa.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Brasa.Data.Seed;

/// <summary>
/// Seeds the bilingual About CMS narrative, fire philosophy, chef highlight, and photography URLs.
/// </summary>
public static class AboutSectionSeed
{
    /// <summary>
    /// Applies the fixed <see cref="AboutSection"/> seed row to the EF Core model builder.
    /// </summary>
    public static void Seed(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AboutSection>().HasData(
            new AboutSection
            {
                Id = 1,
                TitleEn = "Born around live oak embers",
                TitleAz = "Canlı palıd közünün ətrafında doğulan dad",
                SubtitleEn = "Twelve years of open-fire patience, seasonal craft, and unhurried hospitality.",
                SubtitleAz = "On iki illik açıq ocaq səbri, mövsümi sənətkarlıq və səmimi qonaqpərvərlik.",
                StoryParagraph1En = "BRASA began with a single brick hearth, a stack of seasoned white oak, and the conviction that fire needs no disguise. Every morning begins before noon as logs are lit and tended down to glowing beds of clean, aromatic coal.",
                StoryParagraph1Az = "BRASA tək bir kərpic ocaq, quru ağ palıd odunları və alovun heç bir bəzəyə ehtiyacı olmadığına olan inamla başladı. Hər səhər günortadan öncə odunlar alovlandırılır və təmiz, ətirli köz yatağına çevrilənə qədər səbrlə gözlənilir.",
                StoryParagraph2En = "Rather than hiding ingredients behind heavy reductions, our kitchen reads heat by color and hand-feel—searing dry-aged cuts inches from white-hot coals while resting wild seafood gently over cedar smoke.",
                StoryParagraph2Az = "Mətbəximiz məhsulları ağır sousların arxasında gizlətmək əvəzinə istiliyi közün rəngi və əl hissi ilə oxuyur: quru yetişdirilmiş ətlər qızmar kömürün üzərində möhürlənir, təzə dəniz məhsulları isə sidr tüstüsündə zərif bişirilir.",
                StoryParagraph3En = "From the twelve-seat chef's counter facing the open grill to the lantern-lit terrace, every table is paced for conversation, shared plates, and the unmistakable warmth of woodsmoke.",
                StoryParagraph3Az = "Açıq manqalla üz-üzə yerləşən on iki yerlik aşpaz tezgahından fənərlərlə işıqlandırılmış terasa qədər hər masa söhbət, paylaşılan təamlar və odun tüstüsünün unudulmaz istiliyi üçün qurulub.",
                PhilosophyEn = "Three elements guide every plate that leaves our pass: dry-aged patience, live hardwood fire, and salt harvested at the right moment.",
                PhilosophyAz = "Ocağımızdan çıxan hər boşqabı üç prinsip yönləndirir: səbirli yetişdirmə, canlı sərt ağac alovu və doğru anda vurulan dəniz duzu.",
                ChefName = "Mateo Valero",
                ChefRoleEn = "Executive Hearth Chef",
                ChefRoleAz = "Baş Ocaq Aşpazı",
                ChefQuoteEn = "Fire is never just temperature—it is rhythm, timber, and knowing when to step back and let the embers finish the work.",
                ChefQuoteAz = "Alov təkcə dərəcə deyil — o, ritm, doğru ağac seçimi və işi közün tamamlamasına imkan vermək bacarığıdır.",
                PrimaryImageUrl = "https://images.unsplash.com/photo-1546964124-0cce460f38ef?w=900&q=80&auto=format&fit=crop",
                SecondaryImageUrl = "https://images.unsplash.com/photo-1558030006-450675393462?w=900&q=80&auto=format&fit=crop",
                ChefImageUrl = "https://images.unsplash.com/photo-1535980156496-87fc2cfcb832?w=900&q=80&auto=format&fit=crop",
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            });
    }
}
