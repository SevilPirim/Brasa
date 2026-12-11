// File: wwwroot/js/menu-data.js
// Canonical client-side menu catalog metadata, verified Unsplash IDs, NEW_IMAGE_IDS map for new dishes,
// strict diet-badge visibility rules (Rule 1 & Rule 2), clean image-placeholder URL resolver,
// and automatic category item-count calculation.

export const VERIFIED_IMAGE_IDS = {
    burrata: "1555072930-714bba1d24e2",
    octopus: "1535980156496-87fc2cfcb832",
    artichoke: "1519077336050-4ca5cac9d64f",
    salad: "1761315600943-d8a5bb0c499f",
    tomato: "1769458313937-b5ad8f84942e",
    halloumi: "1669472546359-418a98630699",
    ribeye: "1546964124-0cce460f38ef",
    picanha: "1558030006-450675393462",
    shortrib: "1766589152485-9aafd9812a19",
    lamb: "1766589152137-c38daeca5e50",
    chicken: "1627858034922-72a657d6b3c2",
    pizza: "1592229005296-735b0f6c0722",
    flatbread: "1777994505601-fe18ab41f8f0",
    lobster: "1593854989775-ae5e4d9e49e9",
    salmon: "1689672235501-6dc1e56d454c",
    seabass: "1533143708019-ea5cfa80213e",
    choco: "1763208384514-9b8531d62ee6",
    tiramisu: "1782503708390-4e5fff098d57",
    fruit: "1780181612148-20a394ff0dff",
    oldf: "1500217052183-bc01eee1a74e",
    spritz: "1514362545857-3bc16c4c7d1b",
    martini: "1636144924623-b3aea3c5f16c",
    cooler: "1589378938275-947b7adf8665"
};

// Local generated editorial dish photography & verified IDs for new dishes (empty strings fall back to the dark Fraunces placeholder).
export const NEW_IMAGE_IDS = {
    "ember-bread": "/images/dishes/ember-bread.jpg",
    "mushrooms-polenta": "/images/dishes/mushrooms-polenta.jpg",
    "cauliflower-steak": "/images/dishes/cauliflower-steak.jpg",
    "smoked-eggplant": "/images/dishes/smoked-eggplant.jpg",
    "grilled-corn": "/images/dishes/grilled-corn.jpg",
    "flourless-chocolate": VERIFIED_IMAGE_IDS.choco,
    "almond-orange-cake": "/images/dishes/almond-orange-cake.jpg",
    "panna-cotta": "/images/dishes/panna-cotta.jpg"
};

export const MENU_CATEGORIES_DATA = [
    {
        id: 1,
        slug: "starters",
        nameEn: "Starters",
        nameAz: "Başlanğıclar",
        iconKey: "flame-spark",
        sortOrder: 1
    },
    {
        id: 2,
        slug: "from-the-fire",
        nameEn: "From the fire",
        nameAz: "Odun atəşindən",
        iconKey: "hearth-fire",
        sortOrder: 2
    },
    {
        id: 3,
        slug: "sea",
        nameEn: "Sea",
        nameAz: "Dənizdən",
        iconKey: "sea-wave",
        sortOrder: 3
    },
    {
        id: 4,
        slug: "desserts",
        nameEn: "Desserts",
        nameAz: "Şirniyyatlar",
        iconKey: "ember-sweet",
        sortOrder: 4
    },
    {
        id: 5,
        slug: "drinks",
        nameEn: "Drinks",
        nameAz: "İçkilər",
        iconKey: "smoked-glass",
        sortOrder: 5
    }
];

function buildImageUrlFromId(unsplashOrUrl) {
    const raw = String(unsplashOrUrl ?? "").trim();
    if (!raw) return "";
    if (/^https?:\/\//i.test(raw)) {
        // Reject malformed Unsplash URLs missing a photo ID (e.g., ".../photo-?w=900")
        if (/images\.unsplash\.com\/photo-\?/i.test(raw)) return "";
        return raw;
    }
    if (raw.startsWith("/")) {
        return raw;
    }
    return `https://images.unsplash.com/photo-${raw}?w=900&q=80&auto=format&fit=crop`;
}

function makeDishEntry(spec) {
    const slug = spec.slug;
    const isVeg = Boolean(spec.v);
    const isSpicy = Boolean(spec.s);
    const isGf = Boolean(spec.g);
    const dietTags = [];
    if (isVeg) dietTags.push("Vegetarian");
    if (isSpicy) dietTags.push("Spicy");
    if (isGf) dietTags.push("GlutenFree");

    const imgId = Object.prototype.hasOwnProperty.call(NEW_IMAGE_IDS, slug)
        ? NEW_IMAGE_IDS[slug]
        : (VERIFIED_IMAGE_IDS[slug] || "");

    return {
        id: spec.id,
        categoryId: spec.categoryId,
        categorySlug: spec.categorySlug,
        slug,
        nameEn: spec.nameEn,
        nameAz: spec.nameAz,
        descriptionEn: spec.descriptionEn,
        descriptionAz: spec.descriptionAz,
        imageUnsplashId: imgId,
        imageUrl: buildImageUrlFromId(imgId),
        prepMinutes: spec.prepMinutes,
        priceUsd: spec.priceUsd,
        priceAzn: spec.priceAzn,
        isVegetarian: isVeg,
        isSpicy,
        isGlutenFree: isGf,
        dietTags,
        isAvailable: true,
        isFeatured: Boolean(spec.isFeatured),
        sortOrder: spec.sortOrder,
        applicableOptionKind: spec.applicableOptionKind || null
    };
}

export const MENU_ITEMS_DATA = [
    // Starters (CategoryId = 1)
    makeDishEntry({
        id: 1, categoryId: 1, categorySlug: "starters", slug: "burrata",
        nameEn: "Burrata & charred tomato", nameAz: "Burrata və közdə pomidor",
        descriptionEn: "Creamy artisan burrata served over blistered hearth tomatoes, basil oil, and flaky sea salt. Finished with toasted sourdough crumbs for gentle crunch.",
        descriptionAz: "Közdə qızardılmış şirin pomidorlar, təzə reyhan yağı və dəniz duzu ilə təqdim olunan qaymaqlı burrata pendiri. Xırtıldayan ocaq çörəyi qırıntıları ilə tamamlanır.",
        prepMinutes: 12, priceUsd: 16, priceAzn: 27, v: true, isFeatured: true, sortOrder: 1
    }),
    makeDishEntry({
        id: 2, categoryId: 1, categorySlug: "starters", slug: "octopus",
        nameEn: "Grilled octopus", nameAz: "Közdə qızardılmış səkkizayaq",
        descriptionEn: "Char-grilled octopus tentacle glazed with smoked paprika oil over crushed fingerling potatoes. Brightened with preserved lemon and a touch of chili heat.",
        descriptionAz: "Tüstülənmiş paprika yağı ilə şirələnmiş və közdə qızardılmış zərif səkkizayaq əzilmiş körpə kartof üzərində təqdim olunur. Limon qabığı və yüngül acı bibər notları ilə zənginləşdirilib.",
        prepMinutes: 15, priceUsd: 22, priceAzn: 37, s: true, isFeatured: true, sortOrder: 2
    }),
    makeDishEntry({
        id: 3, categoryId: 1, categorySlug: "starters", slug: "artichoke",
        nameEn: "Ember-roasted artichoke", nameAz: "Közləmə ənginar",
        descriptionEn: "Whole globe artichoke roasted directly in white oak embers until tender at the heart. Paired with garlic-herb aioli and charred lemon.",
        descriptionAz: "Ağ palıd közündə özəyinə qədər yumşaldılmış bütöv ənginar. Sarımsaqlı göyərti aioli sousu və kömürdə qızarmış limonla servis edilir.",
        prepMinutes: 14, priceUsd: 14, priceAzn: 24, v: true, g: true, sortOrder: 3
    }),
    makeDishEntry({
        id: 4, categoryId: 1, categorySlug: "starters", slug: "salad",
        nameEn: "Ember chicken salad", nameAz: "Közdə toyuq salatı",
        descriptionEn: "Hearth-seared chicken breast sliced warm over crisp little gem lettuce, shaved fennel, and toasted pumpkin seeds. Tossed in a smoky mustard-shallot dressing.",
        descriptionAz: "Odun atəşində qızardılmış toyuq filesi xırtıldayan kahı yarpaqları, şüyüd kökü və qovrulmuş balqabaq tumları ilə birləşir. Tüstülü xardal-şalot sousu ilə hazırlanır.",
        prepMinutes: 12, priceUsd: 17, priceAzn: 29, sortOrder: 4
    }),
    makeDishEntry({
        id: 5, categoryId: 1, categorySlug: "starters", slug: "tomato",
        nameEn: "Heirloom tomato salad", nameAz: "Yerli pomidor salatı",
        descriptionEn: "Sun-ripened heirloom tomatoes dressed in cold-pressed olive oil, smoked sea water reduction, and wild oregano. Clean, bright, and balanced by subtle woodsmoke.",
        descriptionAz: "Günəşdə yetişmiş ətirli pomidorlar soyuq sıxma zeytun yağı, tüstülənmiş dəniz suyu və dağ kəklikotu ilə təqdim edilir. Zərif odun tüstüsü ətri ilə balanslaşdırılıb.",
        prepMinutes: 8, priceUsd: 13, priceAzn: 22, v: true, g: true, sortOrder: 5
    }),
    makeDishEntry({
        id: 6, categoryId: 1, categorySlug: "starters", slug: "halloumi",
        nameEn: "Grilled halloumi", nameAz: "Közdə hallumi pendiri",
        descriptionEn: "Thick slices of halloumi seared on cast iron over glowing coals until golden and crisp-edged. Finished with thyme blossom honey and crushed pistachios.",
        descriptionAz: "Qızmar kömür üzərində çuqun tavada qızılı qabıq bağlayana qədər qızardılmış hallumi dilimləri. Kəklikotu balı və xırdalanmış püstə ilə tamamlanır.",
        prepMinutes: 10, priceUsd: 15, priceAzn: 25, v: true, sortOrder: 6
    }),
    makeDishEntry({
        id: 24, categoryId: 1, categorySlug: "starters", slug: "ember-bread",
        nameEn: "Gluten-free ember bread", nameAz: "Qlutensiz köz çörəyi",
        descriptionEn: "Blistered hearth bread baked from corn and chickpea flour and brushed with smoked cultured butter. Crisp at the edges with a warm, tender crumb.",
        descriptionAz: "Qarğıdalı və noxud unundan odun sobasında bişirilmiş qlutensiz köz çörəyi. Çırpılmış kərə yağı və dəniz duzu ilə isti servis olunur.",
        prepMinutes: 10, priceUsd: 9, priceAzn: 15, v: true, g: true, sortOrder: 7
    }),
    makeDishEntry({
        id: 25, categoryId: 1, categorySlug: "starters", slug: "mushrooms-polenta",
        nameEn: "Ember-roasted mushrooms on polenta", nameAz: "Polenta üzərində közdə göbələk",
        descriptionEn: "Wild forest mushrooms blistered over white oak embers with thyme and garlic oil. Spooned over silky hearth-warmed heirloom corn polenta.",
        descriptionAz: "Kəklikotu və sarımsaq yağı ilə ağ palıd közündə qızardılmış meşə göbələkləri. Kremli qarğıdalı polentası üzərində isti təqdim edilir.",
        prepMinutes: 14, priceUsd: 15, priceAzn: 25, v: true, g: true, sortOrder: 8
    }),

    // From the fire (CategoryId = 2)
    makeDishEntry({
        id: 7, categoryId: 2, categorySlug: "from-the-fire", slug: "ribeye",
        nameEn: "Dry-aged ribeye 400 g", nameAz: "Quru yetişdirilmiş ribay steyki (400 q)",
        descriptionEn: "35-day dry-aged prime ribeye seared over white-hot oak coals for a deep caramelized crust and marbled center. Rested with smoked sea salt and charred rosemary.",
        descriptionAz: "35 gün quru yetişdirilmiş seçmə ribay steyki ağ palıd kömürü üzərində karamelləşmiş qabıq və şirəli içlik alınana qədər bişirilir. Tüstülü dəniz duzu və közdə rozmarinlə dincəldilir.",
        prepMinutes: 25, priceUsd: 48, priceAzn: 82, isFeatured: true, sortOrder: 1, applicableOptionKind: "Meat"
    }),
    makeDishEntry({
        id: 8, categoryId: 2, categorySlug: "from-the-fire", slug: "picanha",
        nameEn: "Picanha, sliced", nameAz: "Dilimlənmiş pikanya steyki",
        descriptionEn: "Classic South American rump cap grilled over open flame with its crisp fat cap intact, then carved into tender ribbons. Served with bright house chimichurri.",
        descriptionAz: "Xırtıldayan yağ qatını qoruyaraq açıq odun atəşində bişirilmiş klassik pikanya kəsimi nazik dilimlənir. Təravətli ev sayağı çimiçurri sousu ilə servis olunur.",
        prepMinutes: 22, priceUsd: 34, priceAzn: 58, sortOrder: 2, applicableOptionKind: "Meat"
    }),
    makeDishEntry({
        id: 9, categoryId: 2, categorySlug: "from-the-fire", slug: "shortrib",
        nameEn: "12-hour short rib", nameAz: "12 saat bişmiş mal qabırğası",
        descriptionEn: "Beef short rib smoked low and slow over fruitwood for twelve hours, then glazed over the embers in dark espresso jus. Fork-tender with rich, deep smoke.",
        descriptionAz: "12 saat meyvə ağacı tüstüsündə yavaş-yavaş bişirilmiş mal qabırğası sonda közdə tünd qəhvə şirəsi ilə qlazurlanır. Çəngəllə dağılan yumşaqlığa və dərin tüstü dadına malikdir.",
        prepMinutes: 18, priceUsd: 38, priceAzn: 65, sortOrder: 3, applicableOptionKind: "Side"
    }),
    makeDishEntry({
        id: 10, categoryId: 2, categorySlug: "from-the-fire", slug: "lamb",
        nameEn: "Rack of lamb", nameAz: "Quzu qabırğası",
        descriptionEn: "Herb-crusted rack of lamb roasted over glowing hardwood coals for a rosy center and smoky char. Accompanied by roasted garlic jus and mint gremolata.",
        descriptionAz: "Ədviyyatlı otlarla örtülmüş quzu qabırğası qızmar kömür üzərində çəhrayı və şirəli qalacaq şəkildə bişirilir. Közlənmiş sarımsaq sousu və nanəli qremolata ilə təqdim edilir.",
        prepMinutes: 24, priceUsd: 42, priceAzn: 72, sortOrder: 4, applicableOptionKind: "Meat"
    }),
    makeDishEntry({
        id: 11, categoryId: 2, categorySlug: "from-the-fire", slug: "chicken",
        nameEn: "Flame-grilled chicken", nameAz: "Odun atəşində cücə",
        descriptionEn: "Half free-range chicken brined in citrus and smoked paprika, then flame-kissed over oak embers for lacquered crisp skin. Served with charred shallot butter.",
        descriptionAz: "Sitrus və tüstülü paprika şorabasında saxlanılmış kənd cücəsi odun atəşində xırtıldayan qabıqlı olana qədər bişirilir. Közdə qızardılmış şalot yağı ilə servis olunur.",
        prepMinutes: 20, priceUsd: 26, priceAzn: 44, sortOrder: 5, applicableOptionKind: "Side"
    }),
    makeDishEntry({
        id: 12, categoryId: 2, categorySlug: "from-the-fire", slug: "pizza",
        nameEn: "Wood-fired pizza", nameAz: "Odun sobası pizzası",
        descriptionEn: "72-hour fermented sourdough crust blistered in our wood oven with crushed San Marzano tomatoes and fior di latte. Finished with fresh basil and cold-pressed olive oil.",
        descriptionAz: "72 saat mayalandırılmış xəmirdən odun sobasında bişirilmiş, əzilmiş pomidor souslu və fior di latte pendirli pizza. Təzə reyhan və zeytun yağı ilə tamamlanır.",
        prepMinutes: 12, priceUsd: 19, priceAzn: 32, v: true, sortOrder: 6, applicableOptionKind: "Pizza"
    }),
    makeDishEntry({
        id: 13, categoryId: 2, categorySlug: "from-the-fire", slug: "flatbread",
        nameEn: "Lamb flatbread", nameAz: "Quzu ətli odun pidesi",
        descriptionEn: "Hearth-baked flatbread topped with spiced minced lamb, charred sweet peppers, sumac onions, and whipped tahini yogurt. Folded hot from the stone deck.",
        descriptionAz: "Daş sobada bişirilmiş nazik xəmir üzərində ədviyyatlı quzu qiyməsi, közdə şirin bibər, sumaxlı soğan və çırpılmış qatıq sousu. Ocaqdan çıxan kimi isti servis edilir.",
        prepMinutes: 15, priceUsd: 24, priceAzn: 41, s: true, sortOrder: 7
    }),
    makeDishEntry({
        id: 26, categoryId: 2, categorySlug: "from-the-fire", slug: "cauliflower-steak",
        nameEn: "Charred cauliflower steak, tahini & herbs", nameAz: "Közdə gül kələm steyki, tahin və göyərti",
        descriptionEn: "Thick hearth-roasted cauliflower slab seared over white oak coals until nutty and caramelized. Finished with lemon tahini cream, sesame, and torn garden herbs.",
        descriptionAz: "Ağ palıd közündə qızılı və karamelləşmiş qabıq bağlayana qədər bişirilmiş qalın gül kələm steyki. Limonlu tahin sousu, küncüt və təzə göyərti ilə servis edilir.",
        prepMinutes: 16, priceUsd: 19, priceAzn: 32, v: true, g: true, sortOrder: 8
    }),
    makeDishEntry({
        id: 27, categoryId: 2, categorySlug: "from-the-fire", slug: "smoked-eggplant",
        nameEn: "Smoked eggplant, walnut & pomegranate", nameAz: "Tüstülü badımcan, qoz və nar",
        descriptionEn: "Whole heirloom eggplant roasted directly inside glowing hardwood embers until silky, glazed with tart pomegranate molasses, toasted walnuts, and fresh herbs.",
        descriptionAz: "Canlı közün içində yumşaq olana qədər bişirilmiş badımcan turşməzə narşərab, qovrulmuş qoz ləpəsi və təzə göyərti ilə təqdim olunur.",
        prepMinutes: 15, priceUsd: 18, priceAzn: 30, v: true, g: true, sortOrder: 9
    }),
    makeDishEntry({
        id: 28, categoryId: 2, categorySlug: "from-the-fire", slug: "grilled-corn",
        nameEn: "Grilled corn, lime butter & cheese", nameAz: "Közləmə qarğıdalı, laym yağı və pendir",
        descriptionEn: "Sweet golden corn charred over white oak coals to caramelize every kernel. Brushed with lime zest butter and dusted with aged sheep cheese.",
        descriptionAz: "Dənələri karamelləşənə qədər ağ közdə qızardılmış şirin qarğıdalı. Laym qabıqlı kərə yağı və yetişdirilmiş rəndələnmiş pendir ilə tamamlanır.",
        prepMinutes: 10, priceUsd: 12, priceAzn: 20, v: true, g: true, sortOrder: 10
    }),

    // Sea (CategoryId = 3)
    makeDishEntry({
        id: 14, categoryId: 3, categorySlug: "sea", slug: "lobster",
        nameEn: "Smoked lobster & morels", nameAz: "Tüstülənmiş omar və quzuqarnı göbələyi",
        descriptionEn: "Split Atlantic lobster gently smoked over applewood embers and basted with wild morel brown butter. Delicate, sweet shellfish balanced by earthy woodland smoke.",
        descriptionAz: "Alma ağacı közündə yüngülcə tüstülənmiş omar vəhşi quzuqarnı göbələkli qızılı kərə yağı ilə şirələnir. Zərif dəniz dadı meşə göbələyi və odun tüstüsü ilə harmoniyada təqdim olunur.",
        prepMinutes: 20, priceUsd: 54, priceAzn: 92, isFeatured: true, sortOrder: 1
    }),
    makeDishEntry({
        id: 15, categoryId: 3, categorySlug: "sea", slug: "salmon",
        nameEn: "Cedar-plank salmon", nameAz: "Sidr taxtasında qızılbalıq",
        descriptionEn: "Wild salmon fillet roasted slowly atop aromatic soaked cedar planks beside live hearth flames. Glazed with charred orange, dill, and toasted fennel seed.",
        descriptionAz: "Canlı ocaq alovunun yanında ətirli sidr taxtası üzərində yavaş bişirilmiş qızılbalıq filesi. Közdə portağal, şüyüd və qovrulmuş razyana toxumu qlazuru ilə hazırlanır.",
        prepMinutes: 18, priceUsd: 31, priceAzn: 53, sortOrder: 2
    }),
    makeDishEntry({
        id: 16, categoryId: 3, categorySlug: "sea", slug: "seabass",
        nameEn: "Whole sea bass", nameAz: "Közdə bütöv dəniz levreyi",
        descriptionEn: "Whole line-caught sea bass stuffed with lemon, thyme, and fennel fronds, grilled in an iron basket over white coals. Crispy skin with moist, flaky flesh.",
        descriptionAz: "Limon, kəklikotu və şüyüdlə doldurulmuş bütöv dəniz levreyi ağ köz üzərində dəmir tor içində qızardılır. Xırtıldayan dərisi və yumşaq, şirəli əti ilə seçilir.",
        prepMinutes: 22, priceUsd: 36, priceAzn: 61, sortOrder: 3, applicableOptionKind: "Side"
    }),

    // Desserts (CategoryId = 4)
    makeDishEntry({
        id: 17, categoryId: 4, categorySlug: "desserts", slug: "choco",
        nameEn: "Smoked chocolate cake", nameAz: "Tüstülənmiş şokoladlı tort",
        descriptionEn: "Warm dark chocolate ganache torte infused with subtle birch smoke and crowned with smoked sea salt caramel. Served alongside cool vanilla bean cream.",
        descriptionAz: "Ağcaqayın tüstüsü ətri hopdurulmuş isti tünd şokoladlı qanaş tortu tüstülü dəniz duzlu karamel ilə örtülür. Sərin vanilli krem ilə təqdim edilir.",
        prepMinutes: 10, priceUsd: 11, priceAzn: 19, v: true, sortOrder: 1
    }),
    makeDishEntry({
        id: 18, categoryId: 4, categorySlug: "desserts", slug: "tiramisu",
        nameEn: "Tiramisu", nameAz: "Tiramisu",
        descriptionEn: "Classic savoiardi biscuits soaked in dark-roast espresso and aged rum, layered with whipped mascarpone cream. Dusted generously with bitter dark cocoa.",
        descriptionAz: "Tünd qovrulmuş espresso qəhvəsində isladılmış savoyardi peçenyeləri zərif maskarpone kremi ilə qat-qat düzülür. Üzəri acı kakao tozu ilə səpilir.",
        prepMinutes: 8, priceUsd: 10, priceAzn: 17, v: true, sortOrder: 2
    }),
    makeDishEntry({
        id: 19, categoryId: 4, categorySlug: "desserts", slug: "fruit",
        nameEn: "Ember-roasted fruit", nameAz: "Közdə bişmiş meyvələr",
        descriptionEn: "Seasonal stone fruit and figs blistered directly over dying oak coals until jammy and caramelized. Finished with cardamom syrup and whipped labneh.",
        descriptionAz: "Sönməkdə olan palıd közündə karamelləşənə qədər bişirilmiş mövsüm meyvələri və əncir. Hil şərbəti və çırpılmış qaymaqla təqdim olunur.",
        prepMinutes: 12, priceUsd: 12, priceAzn: 20, v: true, g: true, sortOrder: 3
    }),
    makeDishEntry({
        id: 29, categoryId: 4, categorySlug: "desserts", slug: "flourless-chocolate",
        nameEn: "Flourless smoked chocolate cake", nameAz: "Unsuz tüstülü şokolad tortu",
        descriptionEn: "Dense dark chocolate ganache torte baked completely wheat-flour free with gentle birch smoke, flaky sea salt, and chilled vanilla bean mascarpone.",
        descriptionAz: "Buğda unu istifadə edilmədən ağcaqayın tüstüsü ətri ilə hazırlanmış tünd şokolad tortu dəniz duzu və soyuq vanilli krem ilə servis olunur.",
        prepMinutes: 10, priceUsd: 12, priceAzn: 20, v: true, g: true, sortOrder: 4
    }),
    makeDishEntry({
        id: 30, categoryId: 4, categorySlug: "desserts", slug: "almond-orange-cake",
        nameEn: "Burnt almond & orange cake", nameAz: "Qovrulmuş badam və portağal tortu",
        descriptionEn: "Moist flourless sponge made from toasted almonds and simmered whole blood oranges, blistered at the hearth edge and glazed with citrus syrup.",
        descriptionAz: "Qovrulmuş badam unu və bütöv portağaldan hazırlanan yumşaq qlutensiz tort ocaq istisində karamelləşdirilərək sitrus şərbəti ilə tamamlanır.",
        prepMinutes: 11, priceUsd: 11, priceAzn: 19, v: true, g: true, sortOrder: 5
    }),
    makeDishEntry({
        id: 31, categoryId: 4, categorySlug: "desserts", slug: "panna-cotta",
        nameEn: "Vanilla panna cotta, ember berries", nameAz: "Vanilli panna kotta, közlənmiş giləmeyvələr",
        descriptionEn: "Silky Madagascar vanilla bean cream set cool and completely gluten-free, crowned with blackberries and raspberries warmed beside live embers.",
        descriptionAz: "Madagaskar vanili ilə hazırlanmış zərif qaymaqlı panna kotta odun közündə yüngül bişirilmiş böyürtkən və moruq sousu ilə təqdim edilir.",
        prepMinutes: 8, priceUsd: 10, priceAzn: 17, v: true, g: true, sortOrder: 6
    }),

    // Drinks (CategoryId = 5)
    makeDishEntry({
        id: 20, categoryId: 5, categorySlug: "drinks", slug: "oldf",
        nameEn: "Smoked old fashioned", nameAz: "Tüstülü Old Fashioned",
        descriptionEn: "Small-batch bourbon stirred over hand-carved ice with demerara syrup and aromatic bitters, then smoked under charred oak. Silky, warming, and resinous.",
        descriptionAz: "Böyük buz parçası üzərində burbon, qəhvəyi şəkər şərbəti və ətirli bitterlərlə qarışdırılaraq kömürdə yanmış palıd tüstüsü altında təqdim olunur.",
        prepMinutes: 5, priceUsd: 15, priceAzn: 25, sortOrder: 1
    }),
    makeDishEntry({
        id: 21, categoryId: 5, categorySlug: "drinks", slug: "spritz",
        nameEn: "Charred citrus spritz", nameAz: "Közdə sitrus şpritsi",
        descriptionEn: "Flame-caramelized blood orange and grapefruit cordial topped with crisp dry sparkling wine and bitter aperitivo. Bright, effervescent, and lightly smoky.",
        descriptionAz: "Odun alovunda karamelləşdirilmiş qırmızı portağal və qreypfrut şərbəti quru köpüklü şərab və aperitivlə birləşir. Təravətli və yüngül tüstülü dada malikdir.",
        prepMinutes: 4, priceUsd: 13, priceAzn: 22, sortOrder: 2
    }),
    makeDishEntry({
        id: 22, categoryId: 5, categorySlug: "drinks", slug: "martini",
        nameEn: "Espresso martini", nameAz: "Espresso Martini",
        descriptionEn: "Double-shot hearth-roasted espresso shaken cold with grain vodka, coffee liqueur, and roasted cacao nibs. Velvety crema with a crisp cocoa finish.",
        descriptionAz: "İkiqat espresso qəhvəsi, taxıl arağı, qəhvə likörü və qovrulmuş kakao dənələri ilə buzla çalxalanır. Məxməri köpük və zərif kakao sonluğu verir.",
        prepMinutes: 5, priceUsd: 14, priceAzn: 24, sortOrder: 3
    }),
    makeDishEntry({
        id: 23, categoryId: 5, categorySlug: "drinks", slug: "cooler",
        nameEn: "Hibiscus cooler · 0%", nameAz: "Hibiskus sərinləşdiricisi · 0%",
        descriptionEn: "Cold-brewed hibiscus petals infused with charred lime peel, pomegranate molasses, and sparkling botanical water. Vibrant crimson refreshment with zero alcohol.",
        descriptionAz: "Soyuq dəmlənmiş hibiskus ləçəkləri közdə laym qabığı, narşərab və qazlı bitki suyu ilə qarışdırılır. Alkoqolsuz, təravətli və zəngin yaqut rəngli içkidir.",
        prepMinutes: 4, priceUsd: 8, priceAzn: 14, v: true, g: true, sortOrder: 4
    })
];

export const MENU_ITEMS_BY_ID = new Map(MENU_ITEMS_DATA.map((d) => [d.id, d]));
export const MENU_ITEMS_BY_SLUG = new Map(MENU_ITEMS_DATA.map((d) => [d.slug, d]));

// Strict dietary enforcement sets (Rules 1 & 2)
export const MEAT_AND_FISH_SLUGS = new Set([
    "ribeye",
    "picanha",
    "shortrib",
    "lamb",
    "chicken",
    "flatbread",
    "lobster",
    "salmon",
    "seabass",
    "octopus",
    "salad"
]);

export const SPICY_ALLOWED_SLUGS = new Set(["octopus", "flatbread"]);

export const NO_GLUTEN_FREE_SLUGS = new Set([
    ...MEAT_AND_FISH_SLUGS,
    "halloumi",
    "pizza",
    "burrata",
    "choco",
    "tiramisu",
    "oldf",
    "spritz",
    "martini"
]);

export const DIET_SVG_ICONS = {
    veg: `<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M11 20A7 7 0 0 1 9.8 6.1C15.5 5 17 4.48 19 2c1 2 2 4.18 2 8 0 5.5-4.78 10-10 10Z"/><path d="M2 21c0-3 1.85-5.36 5.08-6C9.5 14.52 12 13 13 12"/></svg>`,
    spicy: `<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M8.5 14.5A2.5 2.5 0 0 0 11 12c0-1.38-.5-2-1-3-1.072-2.143-.224-4.054 2-6 .5 2.5 2 4.9 4 6.5 2 1.6 3 3.5 3 5.5a7 7 0 1 1-14 0c0-1.153.433-2.294 1-3a2.5 2.5 0 0 0 2.5 2.5z"/></svg>`,
    gf: `<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><circle cx="12" cy="12" r="9"/><path d="m9 12 2 2 4-4"/></svg>`
};

function findCatalogEntry(itemOrRef) {
    if (!itemOrRef) return null;
    if (typeof itemOrRef === "number") return MENU_ITEMS_BY_ID.get(itemOrRef) || null;
    if (typeof itemOrRef === "string") {
        const lower = itemOrRef.trim().toLowerCase();
        return MENU_ITEMS_BY_SLUG.get(lower) || MENU_ITEMS_DATA.find((d) =>
            d.nameEn.toLowerCase() === lower || d.nameAz.toLowerCase() === lower) || null;
    }
    const id = Number(itemOrRef.menuItemId ?? itemOrRef.id ?? 0);
    if (id > 0 && MENU_ITEMS_BY_ID.has(id)) return MENU_ITEMS_BY_ID.get(id);
    const slug = String(itemOrRef.slug ?? "").trim().toLowerCase();
    if (slug && MENU_ITEMS_BY_SLUG.has(slug)) return MENU_ITEMS_BY_SLUG.get(slug);
    const name = String(itemOrRef.name ?? itemOrRef.nameEn ?? itemOrRef.nameAz ?? "").trim().toLowerCase();
    if (name) {
        return MENU_ITEMS_DATA.find((d) =>
            d.nameEn.toLowerCase() === name || d.nameAz.toLowerCase() === name) || null;
    }
    return null;
}

export function resolveDishImageUrl(itemOrRef) {
    if (!itemOrRef) return "";
    if (typeof itemOrRef === "object" && itemOrRef.isGiftCard) return "";

    const catalog = findCatalogEntry(itemOrRef);
    const slug = String((typeof itemOrRef === "object" ? itemOrRef.slug : "") || catalog?.slug || "").trim().toLowerCase();

    if (slug && Object.prototype.hasOwnProperty.call(NEW_IMAGE_IDS, slug)) {
        return buildImageUrlFromId(NEW_IMAGE_IDS[slug]);
    }

    if (typeof itemOrRef === "object") {
        const fromId = buildImageUrlFromId(itemOrRef.imageUnsplashId);
        if (fromId) return fromId;
        const fromUrl = buildImageUrlFromId(itemOrRef.imageUrl);
        if (fromUrl) return fromUrl;
    }

    if (slug && Object.prototype.hasOwnProperty.call(VERIFIED_IMAGE_IDS, slug)) {
        return buildImageUrlFromId(VERIFIED_IMAGE_IDS[slug]);
    }

    return catalog?.imageUrl || "";
}

export function getEffectiveDietState(itemOrRef, rawTagsOverride = null) {
    const catalog = findCatalogEntry(itemOrRef);
    const obj = typeof itemOrRef === "object" && itemOrRef !== null ? itemOrRef : {};
    if (obj.isGiftCard) {
        return { isVegetarian: false, isSpicy: false, isGlutenFree: false, dietTags: [] };
    }

    const slug = String(obj.slug || catalog?.slug || "").trim().toLowerCase();
    const rawTags = Array.isArray(rawTagsOverride)
        ? rawTagsOverride
        : Array.isArray(obj.dietTags)
            ? obj.dietTags
            : null;
    const tagSet = rawTags ? new Set(rawTags.map((x) => String(x || "").toLowerCase())) : null;

    let isVegetarian = tagSet
        ? tagSet.has("vegetarian")
        : Boolean(obj.isVegetarian ?? catalog?.isVegetarian);
    let isSpicy = tagSet
        ? tagSet.has("spicy")
        : Boolean(obj.isSpicy ?? catalog?.isSpicy);
    let isGlutenFree = tagSet
        ? (tagSet.has("glutenfree") || tagSet.has("gluten-free"))
        : Boolean(obj.isGlutenFree ?? catalog?.isGlutenFree);

    // Enforce Rule 1 & Rule 2 strictly regardless of incoming payload variations
    if (MEAT_AND_FISH_SLUGS.has(slug)) {
        isVegetarian = false;
        isGlutenFree = false;
        isSpicy = SPICY_ALLOWED_SLUGS.has(slug) ? (isSpicy || true) : false;
    } else if (NO_GLUTEN_FREE_SLUGS.has(slug)) {
        isGlutenFree = false;
    }

    const normalizedTags = [];
    if (isVegetarian) normalizedTags.push("Vegetarian");
    if (isSpicy) normalizedTags.push("Spicy");
    if (isGlutenFree) normalizedTags.push("GlutenFree");

    return {
        isVegetarian,
        isSpicy,
        isGlutenFree,
        dietTags: normalizedTags
    };
}

export function sanitizeMenuItemDiet(item) {
    if (!item || typeof item !== "object") return item;
    const diet = getEffectiveDietState(item);
    return {
        ...item,
        imageUrl: resolveDishImageUrl(item),
        isVegetarian: diet.isVegetarian,
        isSpicy: diet.isSpicy,
        isGlutenFree: diet.isGlutenFree,
        dietTags: diet.dietTags
    };
}

export function recalculateCategoryCounts(categories, items) {
    if (!Array.isArray(categories)) return [];
    if (!Array.isArray(items) || items.length === 0) return categories;

    const countsById = new Map();
    const countsBySlug = new Map();
    for (const item of items) {
        if (!item || item.isAvailable === false) continue;
        const catId = Number(item.categoryId || 0);
        if (catId > 0) {
            countsById.set(catId, (countsById.get(catId) || 0) + 1);
        }
        const catSlug = String(item.categorySlug || "").toLowerCase();
        if (catSlug) {
            countsBySlug.set(catSlug, (countsBySlug.get(catSlug) || 0) + 1);
        }
    }

    return categories.map((cat) => {
        const computed = countsById.get(Number(cat.id)) ?? countsBySlug.get(String(cat.slug || "").toLowerCase());
        return typeof computed === "number" ? { ...cat, itemCount: computed } : cat;
    });
}

export const RU_CATEGORY_NAMES = {
    starters: "Закуски",
    "from-the-fire": "С живого огня",
    sea: "Из моря",
    desserts: "Десерты",
    drinks: "Напитки"
};

export const RU_DISH_TRANSLATIONS = {
    burrata: {
        name: "Буррата с обугленными томатами",
        description: "Сливочная фермерская буррата с обожжёнными в очаге томатами, маслом базилика и хлопьями морской соли. Завершается хрустящими сухарями из закваски."
    },
    octopus: {
        name: "Осьминог на гриле",
        description: "Запечённый на углях осьминог в глазури из масла копчёной паприки на подушке из молодого картофеля с лимоном и лёгкой остротой чили."
    },
    artichoke: {
        name: "Артишок на дубовых углях",
        description: "Целый артишок, запечённый прямо в углях белого дуба до нежной сердцевины. Подаётся с чесночно-травяным айоли и обожжённым лимоном."
    },
    salad: {
        name: "Тёплый салат с курицей на огне",
        description: "Обжаренная на углях куриная грудка на хрустящем романо со свежим фенхелем и тыквенными семечками под дымной горчично-шалотной заправкой."
    },
    tomato: {
        name: "Салат из грунтовых томатов",
        description: "Спелые солнечные томаты с оливковым маслом первого отжима, редукцией копчёной морской воды и диким орегано с лёгким ароматом дымка."
    },
    halloumi: {
        name: "Халлуми на чугунной решётке",
        description: "Толстые ломтики халлуми, обжаренные на раскалённом чугуне до золотистой хрустящей корочки. Подаются с тимьяновым мёдом и дроблёными фисташками."
    },
    "ember-bread": {
        name: "Безглютеновый хлеб из печи",
        description: "Румяный хлеб из кукурузной и нутовой муки, выпеченный в дровяном очаге. Подаётся тёплым со взбитым копчёным маслом и морской солью."
    },
    "mushrooms-polenta": {
        name: "Лесные грибы на углях и полента",
        description: "Дикие лесные грибы, обжаренные над дубовыми углями с тимьяном и чесночным маслом. Выкладываются на нежную тёплую кукурузную поленту."
    },
    ribeye: {
        name: "Рибай сухого вызревания 400 г",
        description: "Премиальный отруб 35-дневного сухого вызревания, обжаренный на раскалённых углях белого дуба. Отдыхает с копчёной морской солью и розмарином."
    },
    picanha: {
        name: "Пиканья в нарезке",
        description: "Классический южноамериканский отруб с хрустящей корочкой, приготовленный на открытом пламени и тонко нарезанный. Подаётся с домашним чимичурри."
    },
    shortrib: {
        name: "Говяжьи рёбра 12-часового томления",
        description: "Рёбра, томлённые двенадцать часов в дыму фруктовых пород и глазированные тёмным соусом на эспрессо над углями. Нежнейшее мясо, легко отделяется от кости."
    },
    lamb: {
        name: "Каре ягнёнка в пряных травах",
        description: "Каре ягнёнка в корочке из ароматных трав, запечённое на жару твёрдых пород дерева до сочной розовой середины. С мятной гремолатой и соусом из чеснока."
    },
    chicken: {
        name: "Цыплёнок на живом огне",
        description: "Половина фермерского цыплёнка в цитрусово-папричном маринаде, запечённая на дубовых углях до хрустящей глазированной кожицы. С маслом с обожжённым шалотом."
    },
    pizza: {
        name: "Пицца из дровяной печи",
        description: "Тесто 72-часовой ферментации из дровяной печи с дроблёными томатами Сан-Марцано, моцареллой фьор-ди-латте, свежим базиликом и оливковым маслом."
    },
    flatbread: {
        name: "Лепёшка из очага с ягнёнком",
        description: "Тонкая лепёшка на каменном поду со специями, рубленым ягнёнком, запечённым сладким перцем, сумаховым луком и взбитым тахинным йогуртом."
    },
    "cauliflower-steak": {
        name: "Стейк из цветной капусты, тахини и зелень",
        description: "Толстый стейк из цветной капусты, запечённый на дубовых углях до ореховой карамелизации. Подаётся с лимонным соусом тахини, кунжутом и зеленью."
    },
    "smoked-eggplant": {
        name: "Копчёный баклажан, грецкий орех и гранат",
        description: "Целый баклажан, запечённый прямо в живых углях до шёлковой текстуры. Глазирован наршарабом с обжаренным грецким орехом и свежей зеленью."
    },
    "grilled-corn": {
        name: "Кукуруза гриль с лаймовым маслом и сыром",
        description: "Сладкие початки, обжаренные на белых углях до карамелизации каждого зёрнышка, со сливочным маслом лайма и выдержанным овечьим сыром."
    },
    lobster: {
        name: "Копчёный лобстер и дикие сморчки",
        description: "Атлантический лобстер на мягком дыму яблони, политый тёплым ореховым маслом со сморчками. Нежный морской вкус и глубина древесного дыма."
    },
    salmon: {
        name: "Лосось на кедровой доске",
        description: "Филе дикого лосося, бережно запечённое на ароматной кедровой доске рядом с живым пламенем в глазури из обожжённого апельсина, укропа и фенхеля."
    },
    seabass: {
        name: "Сибас целиком на углях",
        description: "Дикий сибас, фаршированный лимоном, тимьяном и фенхелем и запечённый в решётке над белыми углями до хрустящей кожи и сочной нежной мякоти."
    },
    choco: {
        name: "Копчёный шоколадный торт",
        description: "Тёплый ганаш из тёмного шоколада с лёгким ароматом берёзового дыма, солёной карамелью и шариком нежного ванильного крема."
    },
    tiramisu: {
        name: "Тирамису",
        description: "Классическое печенье савоярди, пропитанное эспрессо тёмной обжарки и выдержанным ромом, со взбитым кремом маскарпоне и горьким какао."
    },
    fruit: {
        name: "Фрукты с угасающих углей",
        description: "Сезонные косточковые фрукты и инжир, карамелизированные на остаточном жаре дубовых углей, с сиропом кардамона и взбитым лабне."
    },
    "flourless-chocolate": {
        name: "Шоколадный торт без муки с дымком",
        description: "Насыщенный торт-ганаш без пшеничной муки с деликатным берёзовым дымом, хлопьями морской соли и прохладным ванильным маскарпоне."
    },
    "almond-orange-cake": {
        name: "Миндально-апельсиновый пирог",
        description: "Нежный безглютеновый бисквит из жареного миндаля и целых красных апельсинов, подрумяненный у края очага в ярком цитрусовом сиропе."
    },
    "panna-cotta": {
        name: "Ванильная панна-котта и печёные ягоды",
        description: "Шёлковая панна-котта без глютена с мадагаскарской ванилью, украшенная ежевикой и малиной, прогретыми у живых углей."
    },
    oldf: {
        name: "Копчёный Old Fashioned",
        description: "Мелкосерийный бурбон на крупном резном льду с демерарой и ароматным биттером, поданный под колпаком с дымом обожжённого дуба."
    },
    spritz: {
        name: "Шприц с обожжённым цитрусом",
        description: "Карамелизированный на пламени красный апельсин и грейпфрут с сухим игристым вином и горьковатым аперитивом. Освежающий баланс и лёгкий дымок."
    },
    martini: {
        name: "Эспрессо-мартини",
        description: "Двойной шот эспрессо свежего помола, взбитый со льдом, зерновой водкой, кофейным ликёром и обжаренными какао-бобами."
    },
    cooler: {
        name: "Освежающий гибискус · 0%",
        description: "Холодный настой каркаде с цедрой обожжённого лайма, гранатовой мелассой и игристой травяной водой. Яркий рубиновый безалкогольный напиток."
    }
};

export const RU_OPTION_NAMES = {
    "doneness-rare": "С кровью (Rare)",
    "doneness-medium-rare": "Слабой прожарки (Medium rare)",
    "doneness-medium": "Средней прожарки (Medium)",
    "doneness-medium-well": "Почти полная (Medium well)",
    "side-herb-fries": "Картофель фри с травами",
    "side-charred-greens": "Зелень на гриле",
    "side-smoked-mash": "Копчёное пюре",
    "addon-bone-marrow-butter": "Масло с костным мозгом",
    "addon-extra-burrata": "Доп. буррата",
    "addon-extra-chimichurri": "Доп. соус чимичурри",
    "rare": "С кровью (Rare)",
    "medium rare": "Слабой прожарки (Medium rare)",
    "medium": "Средней прожарки (Medium)",
    "medium well": "Почти полная (Medium well)",
    "herb fries": "Картофель фри с травами",
    "charred greens": "Зелень на гриле",
    "smoked mash": "Копчёное пюре",
    "bone-marrow butter": "Масло с костным мозгом",
    "extra burrata": "Доп. буррата",
    "extra chimichurri": "Доп. соус чимичурри"
};

export function localizeCategoryName(categoryOrSlug, fallbackName, lang = "en") {
    const cleanSlug = typeof categoryOrSlug === "string"
        ? categoryOrSlug.trim().toLowerCase()
        : String(categoryOrSlug?.slug || "").trim().toLowerCase();
    const catMeta = cleanSlug
        ? MENU_CATEGORIES_DATA.find((c) => c.slug === cleanSlug)
        : MENU_CATEGORIES_DATA.find((c) => c.id === Number(categoryOrSlug?.id));

    if (lang === "ru") {
        const key = cleanSlug || catMeta?.slug || "";
        if (key && RU_CATEGORY_NAMES[key]) return RU_CATEGORY_NAMES[key];
    }
    if (lang === "az" && catMeta?.nameAz) {
        return typeof categoryOrSlug === "object" && categoryOrSlug?.name ? categoryOrSlug.name : catMeta.nameAz;
    }
    return (typeof categoryOrSlug === "object" ? categoryOrSlug?.name : "") || fallbackName || "";
}

export function localizeMenuItem(item, lang = "en") {
    if (!item || typeof item !== "object") return item;
    if (lang !== "ru") return item;
    if (item.isGiftCard) {
        return {
            ...item,
            name: window.BRASA_I18N?.ru?.cart?.giftCardTitle || item.name
        };
    }
    const catalog = findCatalogEntry(item);
    const slug = String(item.slug || catalog?.slug || "").trim().toLowerCase();
    const ruEntry = slug ? RU_DISH_TRANSLATIONS[slug] : null;
    const catSlug = String(item.categorySlug || catalog?.categorySlug || "").trim().toLowerCase();
    const ruCat = catSlug && RU_CATEGORY_NAMES[catSlug]
        ? RU_CATEGORY_NAMES[catSlug]
        : item.categoryId
            ? RU_CATEGORY_NAMES[MENU_CATEGORIES_DATA.find((c) => c.id === Number(item.categoryId))?.slug || ""]
            : null;

    return {
        ...item,
        name: ruEntry?.name || item.name,
        description: ruEntry?.description || item.description,
        categoryName: ruCat || item.categoryName
    };
}

export function localizeOptionName(optionOrName, lang = "en") {
    if (lang !== "ru") {
        return typeof optionOrName === "object" && optionOrName !== null
            ? (optionOrName.name || "")
            : String(optionOrName || "");
    }
    if (typeof optionOrName === "object" && optionOrName !== null) {
        const codeKey = String(optionOrName.code || "").trim().toLowerCase();
        const nameKey = String(optionOrName.nameEn || optionOrName.name || "").trim().toLowerCase();
        return RU_OPTION_NAMES[codeKey] || RU_OPTION_NAMES[nameKey] || optionOrName.name || "";
    }
    const strKey = String(optionOrName || "").trim().toLowerCase();
    return RU_OPTION_NAMES[strKey] || String(optionOrName || "");
}

export function getDishRussianSearchText(itemOrRef) {
    const catalog = findCatalogEntry(itemOrRef);
    const slug = String((typeof itemOrRef === "object" ? itemOrRef?.slug : null) || catalog?.slug || "").trim().toLowerCase();
    const ruDish = slug ? RU_DISH_TRANSLATIONS[slug] : null;
    const catSlug = String((typeof itemOrRef === "object" ? itemOrRef?.categorySlug : null) || catalog?.categorySlug || "").trim().toLowerCase();
    const ruCat = catSlug ? (RU_CATEGORY_NAMES[catSlug] || "") : "";
    const dietWords = [];
    const diet = getEffectiveDietState(itemOrRef);
    if (diet.isVegetarian) dietWords.push("вегетарианское веган овощное");
    if (diet.isSpicy) dietWords.push("острое острая остринкой пикантное чили");
    if (diet.isGlutenFree) dietWords.push("без глютена безглютеновое");
    return [ruDish?.name || "", ruDish?.description || "", ruCat, ...dietWords].join(" ").toLowerCase();
}
