// File: Data/Seed/ReviewSeed.cs
using System;
using Brasa.Domain.Entities;
using Brasa.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Brasa.Data.Seed;

/// <summary>
/// Seeds 10 guest reviews (8 Approved averaging 4.8 / 5.0 and 2 Pending moderation) with EN and AZ copy.
/// </summary>
public static class ReviewSeed
{
    /// <summary>
    /// Applies fixed <see cref="Review"/> seed rows to the EF Core model builder.
    /// </summary>
    public static void Seed(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Review>().HasData(
            // 8 Approved reviews: seven 5-star and one 3-star => 38 / 8 = 4.75 (4.8 at 1 decimal).
            CreateReview(
                1, "Leyla M.", 5,
                "The 7-course counter tasting felt like watching theater—every dish arrived kissed by oak smoke.",
                "7 mərhələli tezgah dadımı sanki canlı tamaşa idi — hər təam palıd tüstüsünün ətri ilə gəlirdi.",
                new DateOnly(2026, 1, 18), ReviewStatus.Approved, Language.Az, isFeatured: true, dayOffset: 18),

            CreateReview(
                2, "Daniel K.", 5,
                "Dry-aged ribeye had an extraordinary crust and the bone-marrow butter melted right into it.",
                "Quru yetişdirilmiş ribay steykinin qızarmış qabığı möhtəşəm idi, sümük iliyi yağı isə içində əridi.",
                new DateOnly(2026, 1, 24), ReviewStatus.Approved, Language.En, isFeatured: true, dayOffset: 24),

            CreateReview(
                3, "Nigar R.", 5,
                "Smoked lobster and the charred octopus starter were unforgettable. Calm, warm atmosphere without rushing.",
                "Tüstülənmiş omar və közdə səkkizayaq unudulmaz idi. Tələsməyən, sakit və səmimi ab-havası var.",
                new DateOnly(2026, 2, 2), ReviewStatus.Approved, Language.Az, isFeatured: true, dayOffset: 33),

            CreateReview(
                4, "Henrik S.", 5,
                "Sitting at Counter 2 watching the chefs manage live coals by hand was the highlight of our week.",
                "2 nömrəli tezgahda aşpazların canlı közü əl ilə idarə etməsini izləmək həftəmizin ən gözəl anı oldu.",
                new DateOnly(2026, 2, 8), ReviewStatus.Approved, Language.En, isFeatured: false, dayOffset: 39),

            CreateReview(
                5, "Aysel T.", 5,
                "Burrata over blistered tomatoes and the smoked chocolate cake turned a quiet dinner into a celebration.",
                "Közdə pomidor üzərində burrata və tüstülənmiş şokoladlı tort sakit şam yeməyimizi bayrama çevirdi.",
                new DateOnly(2026, 2, 14), ReviewStatus.Approved, Language.Az, isFeatured: false, dayOffset: 45),

            CreateReview(
                6, "Marco V.", 3,
                "Incredible wood-fired lamb and warm service, though the terrace felt a little brisk late in the evening.",
                "Odun atəşində bişmiş quzu və xidmət əla idi, sadəcə gec saatda terras bir qədər sərin idi.",
                new DateOnly(2026, 2, 19), ReviewStatus.Approved, Language.En, isFeatured: false, dayOffset: 50),

            CreateReview(
                7, "Kamran H.", 5,
                "Ordered delivery for family dinner—the 12-hour short rib arrived piping hot with intact smoky aroma.",
                "Ailəvi şam üçün çatdırılma sifariş etdik — 12 saat bişmiş qabırğa isti və təravətli tüstü ətri ilə çatdı.",
                new DateOnly(2026, 2, 25), ReviewStatus.Approved, Language.Az, isFeatured: false, dayOffset: 56),

            CreateReview(
                8, "Claire B.", 5,
                "Cedar-plank salmon and the zero-proof hibiscus cooler were bright, balanced, and deeply comforting.",
                "Sidr taxtasında qızılbalıq və alkoqolsuz hibiskus içkisi çox təravətli və balanslı dad təqdim etdi.",
                new DateOnly(2026, 3, 1), ReviewStatus.Approved, Language.En, isFeatured: false, dayOffset: 60),

            // 2 Pending reviews awaiting staff moderation
            CreateReview(
                9, "Rauf E.", 4,
                "Great picanha slicing and attentive team; excited to try the chef's counter tasting on our next visit.",
                "Pikanya kəsimi və komandanın diqqəti çox yaxşı idi; növbəti gəlişimizdə aşpaz tezgahını sınayacağıq.",
                new DateOnly(2026, 3, 4), ReviewStatus.Pending, Language.Az, isFeatured: false, dayOffset: 63),

            CreateReview(
                10, "Elena P.", 5,
                "Wood-fired sourdough pizza with extra burrata had the cleanest blistered char we have tasted.",
                "Əlavə burrata ilə odun sobası pizzası indiyə qədər daddığımız ən təmiz kömür qabığına malik idi.",
                new DateOnly(2026, 3, 6), ReviewStatus.Pending, Language.En, isFeatured: false, dayOffset: 65));
    }

    private static Review CreateReview(
        int id,
        string authorName,
        int rating,
        string commentEn,
        string commentAz,
        DateOnly visitDate,
        ReviewStatus status,
        Language language,
        bool isFeatured,
        int dayOffset) => new()
        {
            Id = id,
            AuthorName = authorName,
            Rating = rating,
            Comment = language == Language.Az ? commentAz : commentEn,
            CommentEn = commentEn,
            CommentAz = commentAz,
            VisitDate = visitDate,
            Status = status,
            Language = language,
            IsFeatured = isFeatured,
            IsDeleted = false,
            CreatedAtUtc = SeedConstants.CreatedAtUtc.AddDays(dayOffset)
        };
}
