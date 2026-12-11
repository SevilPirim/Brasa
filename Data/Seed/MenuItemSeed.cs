// File: Data/Seed/MenuItemSeed.cs
using System.Collections.Generic;
using Brasa.Domain.Entities;
using Brasa.Domain.Enums;
using Brasa.Services.Search;
using Microsoft.EntityFrameworkCore;

namespace Brasa.Data.Seed;

/// <summary>
/// Seeds all 31 canonical BRASA menu items with bilingual descriptions, prices, corrected dietary flags,
/// deterministic Unsplash photo IDs (reusing verified IDs or empty string for upcoming shoots),
/// and precomputed <see cref="MenuItem.NormalizedSearchText"/>.
/// </summary>
public static class MenuItemSeed
{
    private static readonly IReadOnlyDictionary<int, MenuCategory> SeedCategoryMap = new Dictionary<int, MenuCategory>
    {
        [1] = new MenuCategory { Id = 1, Slug = "starters", NameEn = "Starters", NameAz = "Başlanğıclar" },
        [2] = new MenuCategory { Id = 2, Slug = "from-the-fire", NameEn = "From the fire", NameAz = "Odun atəşindən" },
        [3] = new MenuCategory { Id = 3, Slug = "sea", NameEn = "Sea", NameAz = "Dənizdən" },
        [4] = new MenuCategory { Id = 4, Slug = "desserts", NameEn = "Desserts", NameAz = "Şirniyyatlar" },
        [5] = new MenuCategory { Id = 5, Slug = "drinks", NameEn = "Drinks", NameAz = "İçkilər" }
    };

    /// <summary>
    /// Applies fixed <see cref="MenuItem"/> seed rows to the EF Core model builder.
    /// </summary>
    public static void Seed(ModelBuilder modelBuilder)
    {
        MenuItem[] items =
        {
            // ================================================================
            // Starters (CategoryId = 1, Ids 1..6 + New 24..25)
            // ================================================================
            new MenuItem
            {
                Id = 1,
                CategoryId = 1,
                Slug = "burrata",
                NameEn = "Burrata & charred tomato",
                NameAz = "Burrata və közdə pomidor",
                DescriptionEn = "Creamy artisan burrata served over blistered hearth tomatoes, basil oil, and flaky sea salt. Finished with toasted sourdough crumbs for gentle crunch.",
                DescriptionAz = "Közdə qızardılmış şirin pomidorlar, təzə reyhan yağı və dəniz duzu ilə təqdim olunan qaymaqlı burrata pendiri. Xırtıldayan ocaq çörəyi qırıntıları ilə tamamlanır.",
                ImageUnsplashId = "1555072930-714bba1d24e2",
                PrepMinutes = 12,
                DietTags = DietTags.Vegetarian,
                PriceUsd = 16.00m,
                PriceAzn = 27.00m,
                IsAvailable = true,
                IsFeatured = true,
                SortOrder = 1,
                ApplicableOptionKind = null,
                IsDeleted = false,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            },
            new MenuItem
            {
                Id = 2,
                CategoryId = 1,
                Slug = "octopus",
                NameEn = "Grilled octopus",
                NameAz = "Közdə qızardılmış səkkizayaq",
                DescriptionEn = "Char-grilled octopus tentacle glazed with smoked paprika oil over crushed fingerling potatoes. Brightened with preserved lemon and a touch of chili heat.",
                DescriptionAz = "Tüstülənmiş paprika yağı ilə şirələnmiş və közdə qızardılmış zərif səkkizayaq əzilmiş körpə kartof üzərində təqdim olunur. Limon qabığı və yüngül acı bibər notları ilə zənginləşdirilib.",
                ImageUnsplashId = "1535980156496-87fc2cfcb832",
                PrepMinutes = 15,
                DietTags = DietTags.Spicy,
                PriceUsd = 22.00m,
                PriceAzn = 37.00m,
                IsAvailable = true,
                IsFeatured = true,
                SortOrder = 2,
                ApplicableOptionKind = null,
                IsDeleted = false,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            },
            new MenuItem
            {
                Id = 3,
                CategoryId = 1,
                Slug = "artichoke",
                NameEn = "Ember-roasted artichoke",
                NameAz = "Közləmə ənginar",
                DescriptionEn = "Whole globe artichoke roasted directly in white oak embers until tender at the heart. Paired with garlic-herb aioli and charred lemon.",
                DescriptionAz = "Ağ palıd közündə özəyinə qədər yumşaldılmış bütöv ənginar. Sarımsaqlı göyərti aioli sousu və kömürdə qızarmış limonla servis edilir.",
                ImageUnsplashId = "1519077336050-4ca5cac9d64f",
                PrepMinutes = 14,
                DietTags = DietTags.Vegetarian | DietTags.GlutenFree,
                PriceUsd = 14.00m,
                PriceAzn = 24.00m,
                IsAvailable = true,
                IsFeatured = false,
                SortOrder = 3,
                ApplicableOptionKind = null,
                IsDeleted = false,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            },
            new MenuItem
            {
                Id = 4,
                CategoryId = 1,
                Slug = "salad",
                NameEn = "Ember chicken salad",
                NameAz = "Közdə toyuq salatı",
                DescriptionEn = "Hearth-seared chicken breast sliced warm over crisp little gem lettuce, shaved fennel, and toasted pumpkin seeds. Tossed in a smoky mustard-shallot dressing.",
                DescriptionAz = "Odun atəşində qızardılmış toyuq filesi xırtıldayan kahı yarpaqları, şüyüd kökü və qovrulmuş balqabaq tumları ilə birləşir. Tüstülü xardal-şalot sousu ilə hazırlanır.",
                ImageUnsplashId = "1761315600943-d8a5bb0c499f",
                PrepMinutes = 12,
                DietTags = DietTags.None,
                PriceUsd = 17.00m,
                PriceAzn = 29.00m,
                IsAvailable = true,
                IsFeatured = false,
                SortOrder = 4,
                ApplicableOptionKind = null,
                IsDeleted = false,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            },
            new MenuItem
            {
                Id = 5,
                CategoryId = 1,
                Slug = "tomato",
                NameEn = "Heirloom tomato salad",
                NameAz = "Yerli pomidor salatı",
                DescriptionEn = "Sun-ripened heirloom tomatoes dressed in cold-pressed olive oil, smoked sea water reduction, and wild oregano. Clean, bright, and balanced by subtle woodsmoke.",
                DescriptionAz = "Günəşdə yetişmiş ətirli pomidorlar soyuq sıxma zeytun yağı, tüstülənmiş dəniz suyu və dağ kəklikotu ilə təqdim edilir. Zərif odun tüstüsü ətri ilə balanslaşdırılıb.",
                ImageUnsplashId = "1769458313937-b5ad8f84942e",
                PrepMinutes = 8,
                DietTags = DietTags.Vegetarian | DietTags.GlutenFree,
                PriceUsd = 13.00m,
                PriceAzn = 22.00m,
                IsAvailable = true,
                IsFeatured = false,
                SortOrder = 5,
                ApplicableOptionKind = null,
                IsDeleted = false,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            },
            new MenuItem
            {
                Id = 6,
                CategoryId = 1,
                Slug = "halloumi",
                NameEn = "Grilled halloumi",
                NameAz = "Közdə hallumi pendiri",
                DescriptionEn = "Thick slices of halloumi seared on cast iron over glowing coals until golden and crisp-edged. Finished with thyme blossom honey and crushed pistachios.",
                DescriptionAz = "Qızmar kömür üzərində çuqun tavada qızılı qabıq bağlayana qədər qızardılmış hallumi dilimləri. Kəklikotu balı və xırdalanmış püstə ilə tamamlanır.",
                ImageUnsplashId = "1669472546359-418a98630699",
                PrepMinutes = 10,
                DietTags = DietTags.Vegetarian,
                PriceUsd = 15.00m,
                PriceAzn = 25.00m,
                IsAvailable = true,
                IsFeatured = false,
                SortOrder = 6,
                ApplicableOptionKind = null,
                IsDeleted = false,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            },
            new MenuItem
            {
                Id = 24,
                CategoryId = 1,
                Slug = "ember-bread",
                NameEn = "Gluten-free ember bread",
                NameAz = "Qlutensiz köz çörəyi",
                DescriptionEn = "Blistered hearth bread baked from corn and chickpea flour and brushed with smoked cultured butter. Crisp at the edges with a warm, tender crumb.",
                DescriptionAz = "Qarğıdalı və noxud unundan odun sobasında bişirilmiş qlutensiz köz çörəyi. Çırpılmış kərə yağı və dəniz duzu ilə isti servis olunur.",
                ImageUnsplashId = "/images/dishes/ember-bread.jpg",
                PrepMinutes = 10,
                DietTags = DietTags.Vegetarian | DietTags.GlutenFree,
                PriceUsd = 9.00m,
                PriceAzn = 15.00m,
                IsAvailable = true,
                IsFeatured = false,
                SortOrder = 7,
                ApplicableOptionKind = null,
                IsDeleted = false,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            },
            new MenuItem
            {
                Id = 25,
                CategoryId = 1,
                Slug = "mushrooms-polenta",
                NameEn = "Ember-roasted mushrooms on polenta",
                NameAz = "Polenta üzərində közdə göbələk",
                DescriptionEn = "Wild forest mushrooms blistered over white oak embers with thyme and garlic oil. Spooned over silky hearth-warmed heirloom corn polenta.",
                DescriptionAz = "Kəklikotu və sarımsaq yağı ilə ağ palıd közündə qızardılmış meşə göbələkləri. Kremli qarğıdalı polentası üzərində isti təqdim edilir.",
                ImageUnsplashId = "/images/dishes/mushrooms-polenta.jpg",
                PrepMinutes = 14,
                DietTags = DietTags.Vegetarian | DietTags.GlutenFree,
                PriceUsd = 15.00m,
                PriceAzn = 25.00m,
                IsAvailable = true,
                IsFeatured = false,
                SortOrder = 8,
                ApplicableOptionKind = null,
                IsDeleted = false,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            },

            // ================================================================
            // From the fire (CategoryId = 2, Ids 7..13 + New 26..28)
            // ================================================================
            new MenuItem
            {
                Id = 7,
                CategoryId = 2,
                Slug = "ribeye",
                NameEn = "Dry-aged ribeye 400 g",
                NameAz = "Quru yetişdirilmiş ribay steyki (400 q)",
                DescriptionEn = "35-day dry-aged prime ribeye seared over white-hot oak coals for a deep caramelized crust and marbled center. Rested with smoked sea salt and charred rosemary.",
                DescriptionAz = "35 gün quru yetişdirilmiş seçmə ribay steyki ağ palıd kömürü üzərində karamelləşmiş qabıq və şirəli içlik alınana qədər bişirilir. Tüstülü dəniz duzu və közdə rozmarinlə dincəldilir.",
                ImageUnsplashId = "1546964124-0cce460f38ef",
                PrepMinutes = 25,
                DietTags = DietTags.None,
                PriceUsd = 48.00m,
                PriceAzn = 82.00m,
                IsAvailable = true,
                IsFeatured = true,
                SortOrder = 1,
                ApplicableOptionKind = OptionApplicability.Meat,
                IsDeleted = false,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            },
            new MenuItem
            {
                Id = 8,
                CategoryId = 2,
                Slug = "picanha",
                NameEn = "Picanha, sliced",
                NameAz = "Dilimlənmiş pikanya steyki",
                DescriptionEn = "Classic South American rump cap grilled over open flame with its crisp fat cap intact, then carved into tender ribbons. Served with bright house chimichurri.",
                DescriptionAz = "Xırtıldayan yağ qatını qoruyaraq açıq odun atəşində bişirilmiş klassik pikanya kəsimi nazik dilimlənir. Təravətli ev sayağı çimiçurri sousu ilə servis olunur.",
                ImageUnsplashId = "1558030006-450675393462",
                PrepMinutes = 22,
                DietTags = DietTags.None,
                PriceUsd = 34.00m,
                PriceAzn = 58.00m,
                IsAvailable = true,
                IsFeatured = false,
                SortOrder = 2,
                ApplicableOptionKind = OptionApplicability.Meat,
                IsDeleted = false,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            },
            new MenuItem
            {
                Id = 9,
                CategoryId = 2,
                Slug = "shortrib",
                NameEn = "12-hour short rib",
                NameAz = "12 saat bişmiş mal qabırğası",
                DescriptionEn = "Beef short rib smoked low and slow over fruitwood for twelve hours, then glazed over the embers in dark espresso jus. Fork-tender with rich, deep smoke.",
                DescriptionAz = "12 saat meyvə ağacı tüstüsündə yavaş-yavaş bişirilmiş mal qabırğası sonda közdə tünd qəhvə şirəsi ilə qlazurlanır. Çəngəllə dağılan yumşaqlığa və dərin tüstü dadına malikdir.",
                ImageUnsplashId = "1766589152485-9aafd9812a19",
                PrepMinutes = 18,
                DietTags = DietTags.None,
                PriceUsd = 38.00m,
                PriceAzn = 65.00m,
                IsAvailable = true,
                IsFeatured = false,
                SortOrder = 3,
                ApplicableOptionKind = OptionApplicability.Side,
                IsDeleted = false,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            },
            new MenuItem
            {
                Id = 10,
                CategoryId = 2,
                Slug = "lamb",
                NameEn = "Rack of lamb",
                NameAz = "Quzu qabırğası",
                DescriptionEn = "Herb-crusted rack of lamb roasted over glowing hardwood coals for a rosy center and smoky char. Accompanied by roasted garlic jus and mint gremolata.",
                DescriptionAz = "Ədviyyatlı otlarla örtülmüş quzu qabırğası qızmar kömür üzərində çəhrayı və şirəli qalacaq şəkildə bişirilir. Közlənmiş sarımsaq sousu və nanəli qremolata ilə təqdim edilir.",
                ImageUnsplashId = "1766589152137-c38daeca5e50",
                PrepMinutes = 24,
                DietTags = DietTags.None,
                PriceUsd = 42.00m,
                PriceAzn = 72.00m,
                IsAvailable = true,
                IsFeatured = false,
                SortOrder = 4,
                ApplicableOptionKind = OptionApplicability.Meat,
                IsDeleted = false,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            },
            new MenuItem
            {
                Id = 11,
                CategoryId = 2,
                Slug = "chicken",
                NameEn = "Flame-grilled chicken",
                NameAz = "Odun atəşində cücə",
                DescriptionEn = "Half free-range chicken brined in citrus and smoked paprika, then flame-kissed over oak embers for lacquered crisp skin. Served with charred shallot butter.",
                DescriptionAz = "Sitrus və tüstülü paprika şorabasında saxlanılmış kənd cücəsi odun atəşində xırtıldayan qabıqlı olana qədər bişirilir. Közdə qızardılmış şalot yağı ilə servis olunur.",
                ImageUnsplashId = "1627858034922-72a657d6b3c2",
                PrepMinutes = 20,
                DietTags = DietTags.None,
                PriceUsd = 26.00m,
                PriceAzn = 44.00m,
                IsAvailable = true,
                IsFeatured = false,
                SortOrder = 5,
                ApplicableOptionKind = OptionApplicability.Side,
                IsDeleted = false,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            },
            new MenuItem
            {
                Id = 12,
                CategoryId = 2,
                Slug = "pizza",
                NameEn = "Wood-fired pizza",
                NameAz = "Odun sobası pizzası",
                DescriptionEn = "72-hour fermented sourdough crust blistered in our wood oven with crushed San Marzano tomatoes and fior di latte. Finished with fresh basil and cold-pressed olive oil.",
                DescriptionAz = "72 saat mayalandırılmış xəmirdən odun sobasında bişirilmiş, əzilmiş pomidor souslu və fior di latte pendirli pizza. Təzə reyhan və zeytun yağı ilə tamamlanır.",
                ImageUnsplashId = "1592229005296-735b0f6c0722",
                PrepMinutes = 12,
                DietTags = DietTags.Vegetarian,
                PriceUsd = 19.00m,
                PriceAzn = 32.00m,
                IsAvailable = true,
                IsFeatured = false,
                SortOrder = 6,
                ApplicableOptionKind = OptionApplicability.Pizza,
                IsDeleted = false,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            },
            new MenuItem
            {
                Id = 13,
                CategoryId = 2,
                Slug = "flatbread",
                NameEn = "Lamb flatbread",
                NameAz = "Quzu ətli odun pidesi",
                DescriptionEn = "Hearth-baked flatbread topped with spiced minced lamb, charred sweet peppers, sumac onions, and whipped tahini yogurt. Folded hot from the stone deck.",
                DescriptionAz = "Daş sobada bişirilmiş nazik xəmir üzərində ədviyyatlı quzu qiyməsi, közdə şirin bibər, sumaxlı soğan və çırpılmış qatıq sousu. Ocaqdan çıxan kimi isti servis edilir.",
                ImageUnsplashId = "1777994505601-fe18ab41f8f0",
                PrepMinutes = 15,
                DietTags = DietTags.Spicy,
                PriceUsd = 24.00m,
                PriceAzn = 41.00m,
                IsAvailable = true,
                IsFeatured = false,
                SortOrder = 7,
                ApplicableOptionKind = null,
                IsDeleted = false,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            },
            new MenuItem
            {
                Id = 26,
                CategoryId = 2,
                Slug = "cauliflower-steak",
                NameEn = "Charred cauliflower steak, tahini & herbs",
                NameAz = "Közdə gül kələm steyki, tahin və göyərti",
                DescriptionEn = "Thick hearth-roasted cauliflower slab seared over white oak coals until nutty and caramelized. Finished with lemon tahini cream, sesame, and torn garden herbs.",
                DescriptionAz = "Ağ palıd közündə qızılı və karamelləşmiş qabıq bağlayana qədər bişirilmiş qalın gül kələm steyki. Limonlu tahin sousu, küncüt və təzə göyərti ilə servis edilir.",
                ImageUnsplashId = "/images/dishes/cauliflower-steak.jpg",
                PrepMinutes = 16,
                DietTags = DietTags.Vegetarian | DietTags.GlutenFree,
                PriceUsd = 19.00m,
                PriceAzn = 32.00m,
                IsAvailable = true,
                IsFeatured = false,
                SortOrder = 8,
                ApplicableOptionKind = null,
                IsDeleted = false,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            },
            new MenuItem
            {
                Id = 27,
                CategoryId = 2,
                Slug = "smoked-eggplant",
                NameEn = "Smoked eggplant, walnut & pomegranate",
                NameAz = "Tüstülü badımcan, qoz və nar",
                DescriptionEn = "Whole heirloom eggplant roasted directly inside glowing hardwood embers until silky, glazed with tart pomegranate molasses, toasted walnuts, and fresh herbs.",
                DescriptionAz = "Canlı közün içində yumşaq olana qədər bişirilmiş badımcan turşməzə narşərab, qovrulmuş qoz ləpəsi və təzə göyərti ilə təqdim olunur.",
                ImageUnsplashId = "/images/dishes/smoked-eggplant.jpg",
                PrepMinutes = 15,
                DietTags = DietTags.Vegetarian | DietTags.GlutenFree,
                PriceUsd = 18.00m,
                PriceAzn = 30.00m,
                IsAvailable = true,
                IsFeatured = false,
                SortOrder = 9,
                ApplicableOptionKind = null,
                IsDeleted = false,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            },
            new MenuItem
            {
                Id = 28,
                CategoryId = 2,
                Slug = "grilled-corn",
                NameEn = "Grilled corn, lime butter & cheese",
                NameAz = "Közləmə qarğıdalı, laym yağı və pendir",
                DescriptionEn = "Sweet golden corn charred over white oak coals to caramelize every kernel. Brushed with lime zest butter and dusted with aged sheep cheese.",
                DescriptionAz = "Dənələri karamelləşənə qədər ağ közdə qızardılmış şirin qarğıdalı. Laym qabıqlı kərə yağı və yetişdirilmiş rəndələnmiş pendir ilə tamamlanır.",
                ImageUnsplashId = "/images/dishes/grilled-corn.jpg",
                PrepMinutes = 10,
                DietTags = DietTags.Vegetarian | DietTags.GlutenFree,
                PriceUsd = 12.00m,
                PriceAzn = 20.00m,
                IsAvailable = true,
                IsFeatured = false,
                SortOrder = 10,
                ApplicableOptionKind = null,
                IsDeleted = false,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            },

            // ================================================================
            // Sea (CategoryId = 3, Ids 14..16)
            // ================================================================
            new MenuItem
            {
                Id = 14,
                CategoryId = 3,
                Slug = "lobster",
                NameEn = "Smoked lobster & morels",
                NameAz = "Tüstülənmiş omar və quzuqarnı göbələyi",
                DescriptionEn = "Split Atlantic lobster gently smoked over applewood embers and basted with wild morel brown butter. Delicate, sweet shellfish balanced by earthy woodland smoke.",
                DescriptionAz = "Alma ağacı közündə yüngülcə tüstülənmiş omar vəhşi quzuqarnı göbələkli qızılı kərə yağı ilə şirələnir. Zərif dəniz dadı meşə göbələyi və odun tüstüsü ilə harmoniyada təqdim olunur.",
                ImageUnsplashId = "1593854989775-ae5e4d9e49e9",
                PrepMinutes = 20,
                DietTags = DietTags.None,
                PriceUsd = 54.00m,
                PriceAzn = 92.00m,
                IsAvailable = true,
                IsFeatured = true,
                SortOrder = 1,
                ApplicableOptionKind = null,
                IsDeleted = false,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            },
            new MenuItem
            {
                Id = 15,
                CategoryId = 3,
                Slug = "salmon",
                NameEn = "Cedar-plank salmon",
                NameAz = "Sidr taxtasında qızılbalıq",
                DescriptionEn = "Wild salmon fillet roasted slowly atop aromatic soaked cedar planks beside live hearth flames. Glazed with charred orange, dill, and toasted fennel seed.",
                DescriptionAz = "Canlı ocaq alovunun yanında ətirli sidr taxtası üzərində yavaş bişirilmiş qızılbalıq filesi. Közdə portağal, şüyüd və qovrulmuş razyana toxumu qlazuru ilə hazırlanır.",
                ImageUnsplashId = "1689672235501-6dc1e56d454c",
                PrepMinutes = 18,
                DietTags = DietTags.None,
                PriceUsd = 31.00m,
                PriceAzn = 53.00m,
                IsAvailable = true,
                IsFeatured = false,
                SortOrder = 2,
                ApplicableOptionKind = null,
                IsDeleted = false,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            },
            new MenuItem
            {
                Id = 16,
                CategoryId = 3,
                Slug = "seabass",
                NameEn = "Whole sea bass",
                NameAz = "Közdə bütöv dəniz levreyi",
                DescriptionEn = "Whole line-caught sea bass stuffed with lemon, thyme, and fennel fronds, grilled in an iron basket over white coals. Crispy skin with moist, flaky flesh.",
                DescriptionAz = "Limon, kəklikotu və şüyüdlə doldurulmuş bütöv dəniz levreyi ağ köz üzərində dəmir tor içində qızardılır. Xırtıldayan dərisi və yumşaq, şirəli əti ilə seçilir.",
                ImageUnsplashId = "1533143708019-ea5cfa80213e",
                PrepMinutes = 22,
                DietTags = DietTags.None,
                PriceUsd = 36.00m,
                PriceAzn = 61.00m,
                IsAvailable = true,
                IsFeatured = false,
                SortOrder = 3,
                ApplicableOptionKind = OptionApplicability.Side,
                IsDeleted = false,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            },

            // ================================================================
            // Desserts (CategoryId = 4, Ids 17..19 + New 29..31)
            // ================================================================
            new MenuItem
            {
                Id = 17,
                CategoryId = 4,
                Slug = "choco",
                NameEn = "Smoked chocolate cake",
                NameAz = "Tüstülənmiş şokoladlı tort",
                DescriptionEn = "Warm dark chocolate ganache torte infused with subtle birch smoke and crowned with smoked sea salt caramel. Served alongside cool vanilla bean cream.",
                DescriptionAz = "Ağcaqayın tüstüsü ətri hopdurulmuş isti tünd şokoladlı qanaş tortu tüstülü dəniz duzlu karamel ilə örtülür. Sərin vanilli krem ilə təqdim edilir.",
                ImageUnsplashId = "1763208384514-9b8531d62ee6",
                PrepMinutes = 10,
                DietTags = DietTags.Vegetarian,
                PriceUsd = 11.00m,
                PriceAzn = 19.00m,
                IsAvailable = true,
                IsFeatured = false,
                SortOrder = 1,
                ApplicableOptionKind = null,
                IsDeleted = false,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            },
            new MenuItem
            {
                Id = 18,
                CategoryId = 4,
                Slug = "tiramisu",
                NameEn = "Tiramisu",
                NameAz = "Tiramisu",
                DescriptionEn = "Classic savoiardi biscuits soaked in dark-roast espresso and aged rum, layered with whipped mascarpone cream. Dusted generously with bitter dark cocoa.",
                DescriptionAz = "Tünd qovrulmuş espresso qəhvəsində isladılmış savoyardi peçenyeləri zərif maskarpone kremi ilə qat-qat düzülür. Üzəri acı kakao tozu ilə səpilir.",
                ImageUnsplashId = "1782503708390-4e5fff098d57",
                PrepMinutes = 8,
                DietTags = DietTags.Vegetarian,
                PriceUsd = 10.00m,
                PriceAzn = 17.00m,
                IsAvailable = true,
                IsFeatured = false,
                SortOrder = 2,
                ApplicableOptionKind = null,
                IsDeleted = false,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            },
            new MenuItem
            {
                Id = 19,
                CategoryId = 4,
                Slug = "fruit",
                NameEn = "Ember-roasted fruit",
                NameAz = "Közdə bişmiş meyvələr",
                DescriptionEn = "Seasonal stone fruit and figs blistered directly over dying oak coals until jammy and caramelized. Finished with cardamom syrup and whipped labneh.",
                DescriptionAz = "Sönməkdə olan palıd közündə karamelləşənə qədər bişirilmiş mövsüm meyvələri və əncir. Hil şərbəti və çırpılmış qaymaqla təqdim olunur.",
                ImageUnsplashId = "1780181612148-20a394ff0dff",
                PrepMinutes = 12,
                DietTags = DietTags.Vegetarian | DietTags.GlutenFree,
                PriceUsd = 12.00m,
                PriceAzn = 20.00m,
                IsAvailable = true,
                IsFeatured = false,
                SortOrder = 3,
                ApplicableOptionKind = null,
                IsDeleted = false,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            },
            new MenuItem
            {
                Id = 29,
                CategoryId = 4,
                Slug = "flourless-chocolate",
                NameEn = "Flourless smoked chocolate cake",
                NameAz = "Unsuz tüstülü şokolad tortu",
                DescriptionEn = "Dense dark chocolate ganache torte baked completely wheat-flour free with gentle birch smoke, flaky sea salt, and chilled vanilla bean mascarpone.",
                DescriptionAz = "Buğda unu istifadə edilmədən ağcaqayın tüstüsü ətri ilə hazırlanmış tünd şokolad tortu dəniz duzu və soyuq vanilli krem ilə servis olunur.",
                ImageUnsplashId = "1763208384514-9b8531d62ee6",
                PrepMinutes = 10,
                DietTags = DietTags.Vegetarian | DietTags.GlutenFree,
                PriceUsd = 12.00m,
                PriceAzn = 20.00m,
                IsAvailable = true,
                IsFeatured = false,
                SortOrder = 4,
                ApplicableOptionKind = null,
                IsDeleted = false,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            },
            new MenuItem
            {
                Id = 30,
                CategoryId = 4,
                Slug = "almond-orange-cake",
                NameEn = "Burnt almond & orange cake",
                NameAz = "Qovrulmuş badam və portağal tortu",
                DescriptionEn = "Moist flourless sponge made from toasted almonds and simmered whole blood oranges, blistered at the hearth edge and glazed with citrus syrup.",
                DescriptionAz = "Qovrulmuş badam unu və bütöv portağaldan hazırlanan yumşaq qlutensiz tort ocaq istisində karamelləşdirilərək sitrus şərbəti ilə tamamlanır.",
                ImageUnsplashId = "/images/dishes/almond-orange-cake.jpg",
                PrepMinutes = 11,
                DietTags = DietTags.Vegetarian | DietTags.GlutenFree,
                PriceUsd = 11.00m,
                PriceAzn = 19.00m,
                IsAvailable = true,
                IsFeatured = false,
                SortOrder = 5,
                ApplicableOptionKind = null,
                IsDeleted = false,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            },
            new MenuItem
            {
                Id = 31,
                CategoryId = 4,
                Slug = "panna-cotta",
                NameEn = "Vanilla panna cotta, ember berries",
                NameAz = "Vanilli panna kotta, közlənmiş giləmeyvələr",
                DescriptionEn = "Silky Madagascar vanilla bean cream set cool and completely gluten-free, crowned with blackberries and raspberries warmed beside live embers.",
                DescriptionAz = "Madagaskar vanili ilə hazırlanmış zərif qaymaqlı panna kotta odun közündə yüngül bişirilmiş böyürtkən və moruq sousu ilə təqdim edilir.",
                ImageUnsplashId = "/images/dishes/panna-cotta.jpg",
                PrepMinutes = 8,
                DietTags = DietTags.Vegetarian | DietTags.GlutenFree,
                PriceUsd = 10.00m,
                PriceAzn = 17.00m,
                IsAvailable = true,
                IsFeatured = false,
                SortOrder = 6,
                ApplicableOptionKind = null,
                IsDeleted = false,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            },

            // ================================================================
            // Drinks (CategoryId = 5, Ids 20..23)
            // ================================================================
            new MenuItem
            {
                Id = 20,
                CategoryId = 5,
                Slug = "oldf",
                NameEn = "Smoked old fashioned",
                NameAz = "Tüstülü Old Fashioned",
                DescriptionEn = "Small-batch bourbon stirred over hand-carved ice with demerara syrup and aromatic bitters, then smoked under charred oak. Silky, warming, and resinous.",
                DescriptionAz = "Böyük buz parçası üzərində burbon, qəhvəyi şəkər şərbəti və ətirli bitterlərlə qarışdırılaraq kömürdə yanmış palıd tüstüsü altında təqdim olunur.",
                ImageUnsplashId = "1500217052183-bc01eee1a74e",
                PrepMinutes = 5,
                DietTags = DietTags.None,
                PriceUsd = 15.00m,
                PriceAzn = 25.00m,
                IsAvailable = true,
                IsFeatured = false,
                SortOrder = 1,
                ApplicableOptionKind = null,
                IsDeleted = false,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            },
            new MenuItem
            {
                Id = 21,
                CategoryId = 5,
                Slug = "spritz",
                NameEn = "Charred citrus spritz",
                NameAz = "Közdə sitrus şpritsi",
                DescriptionEn = "Flame-caramelized blood orange and grapefruit cordial topped with crisp dry sparkling wine and bitter aperitivo. Bright, effervescent, and lightly smoky.",
                DescriptionAz = "Odun alovunda karamelləşdirilmiş qırmızı portağal və qreypfrut şərbəti quru köpüklü şərab və aperitivlə birləşir. Təravətli və yüngül tüstülü dada malikdir.",
                ImageUnsplashId = "1514362545857-3bc16c4c7d1b",
                PrepMinutes = 4,
                DietTags = DietTags.None,
                PriceUsd = 13.00m,
                PriceAzn = 22.00m,
                IsAvailable = true,
                IsFeatured = false,
                SortOrder = 2,
                ApplicableOptionKind = null,
                IsDeleted = false,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            },
            new MenuItem
            {
                Id = 22,
                CategoryId = 5,
                Slug = "martini",
                NameEn = "Espresso martini",
                NameAz = "Espresso Martini",
                DescriptionEn = "Double-shot hearth-roasted espresso shaken cold with grain vodka, coffee liqueur, and roasted cacao nibs. Velvety crema with a crisp cocoa finish.",
                DescriptionAz = "İkiqat espresso qəhvəsi, taxıl arağı, qəhvə likörü və qovrulmuş kakao dənələri ilə buzla çalxalanır. Məxməri köpük və zərif kakao sonluğu verir.",
                ImageUnsplashId = "1636144924623-b3aea3c5f16c",
                PrepMinutes = 5,
                DietTags = DietTags.None,
                PriceUsd = 14.00m,
                PriceAzn = 24.00m,
                IsAvailable = true,
                IsFeatured = false,
                SortOrder = 3,
                ApplicableOptionKind = null,
                IsDeleted = false,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            },
            new MenuItem
            {
                Id = 23,
                CategoryId = 5,
                Slug = "cooler",
                NameEn = "Hibiscus cooler · 0%",
                NameAz = "Hibiskus sərinləşdiricisi · 0%",
                DescriptionEn = "Cold-brewed hibiscus petals infused with charred lime peel, pomegranate molasses, and sparkling botanical water. Vibrant crimson refreshment with zero alcohol.",
                DescriptionAz = "Soyuq dəmlənmiş hibiskus ləçəkləri közdə laym qabığı, narşərab və qazlı bitki suyu ilə qarışdırılır. Alkoqolsuz, təravətli və zəngin yaqut rəngli içkidir.",
                ImageUnsplashId = "1589378938275-947b7adf8665",
                PrepMinutes = 4,
                DietTags = DietTags.Vegetarian | DietTags.GlutenFree,
                PriceUsd = 8.00m,
                PriceAzn = 14.00m,
                IsAvailable = true,
                IsFeatured = false,
                SortOrder = 4,
                ApplicableOptionKind = null,
                IsDeleted = false,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            }
        };

        foreach (MenuItem item in items)
        {
            SeedCategoryMap.TryGetValue(item.CategoryId, out MenuCategory? category);
            item.NormalizedSearchText = SearchTextBuilder.Build(item, category);
        }

        modelBuilder.Entity<MenuItem>().HasData(items);
    }
}
