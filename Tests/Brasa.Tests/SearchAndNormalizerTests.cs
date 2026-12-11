// File: Tests/Brasa.Tests/SearchAndNormalizerTests.cs
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Brasa.Data;
using Brasa.Data.Seed;
using Brasa.Domain.Entities;
using Brasa.Domain.Enums;
using Brasa.Services.Common;
using Brasa.Services.DTOs;
using Brasa.Services.Implementations;
using Brasa.Services.Search;
using Brasa.Services.Validators;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Brasa.Tests;

/// <summary>
/// Unit and integration tests covering Azerbaijani diacritic normalization (<see cref="TextNormalizer"/>),
/// composite indexing (<see cref="SearchTextBuilder"/>), scoring hierarchy, false-match prevention, and autocomplete.
/// </summary>
public sealed class SearchAndNormalizerTests
{
    [Fact]
    public void TextNormalizer_MapsAllAzerbaijaniSpecialLetters_CaseAndDiacriticInsensitively()
    {
        const string input = "Əə Iı İi Öö Üü Çç Şş Ğğ — Tüstülənmiş İlıq Çörək & Qəhvə!";

        string normalized = TextNormalizer.Normalize(input);

        Assert.Equal("ee ii ii oo uu cc ss gg tustulenmis iliq corek qehve", normalized);
    }

    [Fact]
    public void TextNormalizer_HandlesSchwaAndDecomposedCombiningMarks_Identically()
    {
        string precomposed = "Köftə Ənginar Şiş";
        string decomposed = precomposed.Normalize(System.Text.NormalizationForm.FormD);

        Assert.Equal("kofte enginar sis", TextNormalizer.Normalize(precomposed));
        Assert.Equal("kofte enginar sis", TextNormalizer.Normalize(decomposed));
        Assert.Equal("kofte", TextNormalizer.Normalize("KÖFTƏ"));
        Assert.Equal("et", TextNormalizer.Normalize("ƏT"));
    }

    [Fact]
    public async Task SearchAsync_Kofte_MatchesKofteDishWithDiacritics_ViaNormalizedQuery()
    {
        await using BrasaDbContext db = CreateSeededContext();
        MenuCategory fireCategory = await db.MenuCategories.FirstAsync(c => c.Slug == "from-the-fire");

        var kofte = new MenuItem
        {
            Id = 101,
            CategoryId = fireCategory.Id,
            Category = fireCategory,
            Slug = "kofte",
            NameEn = "Oak-grilled meatballs",
            NameAz = "Közləmə Quzu Köftə",
            DescriptionEn = "Spiced lamb kofte grilled over glowing coals.",
            DescriptionAz = "Palıd közündə bişmiş ədviyyatlı quzu köftəsi.",
            ImageUnsplashId = "1544025162-d76694265947",
            PrepMinutes = 18,
            DietTags = DietTags.None,
            PriceUsd = 26.00m,
            PriceAzn = 44.00m,
            IsAvailable = true,
            SortOrder = 20
        };
        kofte.NormalizedSearchText = SearchTextBuilder.Build(kofte, fireCategory);
        db.MenuItems.Add(kofte);
        await db.SaveChangesAsync();

        SearchService service = CreateService(db);
        Result<SearchResponse> result = await service.SearchAsync(
            new SearchRequest { Q = "kofte", Lang = "az" },
            Language.Az);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal(1, result.Value.Total);
        Assert.Single(result.Value.Items);
        Assert.Equal("kofte", result.Value.Items[0].Slug);
        Assert.Equal(SearchMatchField.Name, result.Value.Items[0].MatchedIn);
        Assert.Equal("Közləmə Quzu Köftə", result.Value.Items[0].Name);
        Assert.Equal("₼", result.Value.Items[0].CurrencySymbol);
    }

    [Fact]
    public async Task SearchAsync_Tustulenmis_MatchesSmokedDishesAndPrioritizesNameMatches()
    {
        await using BrasaDbContext db = CreateSeededContext();
        SearchService service = CreateService(db);

        Result<SearchResponse> result = await service.SearchAsync(
            new SearchRequest { Q = "tustulenmis", Lang = "az", Take = 20 },
            Language.Az);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.True(result.Value.Total >= 4);

        // Name-level matches ("Tüstülənmiş omar...", "Tüstülənmiş şokoladlı tort") must outrank description matches.
        List<SearchResultItemDto> topTwo = result.Value.Items.Take(2).ToList();
        Assert.All(topTwo, item => Assert.Equal(SearchMatchField.Name, item.MatchedIn));
        Assert.Contains(topTwo, x => x.Slug == "lobster");
        Assert.Contains(topTwo, x => x.Slug == "choco");

        SearchResultItemDto octopus = Assert.Single(result.Value.Items, x => x.Slug == "octopus");
        Assert.Equal(SearchMatchField.Description, octopus.MatchedIn);
    }

    [Fact]
    public async Task SearchAsync_Bal_ReturnsHoneyDishAndPreventsMidWordOrLongWordWrongMatches()
    {
        await using BrasaDbContext db = CreateSeededContext();
        MenuCategory starters = await db.MenuCategories.FirstAsync(c => c.Slug == "starters");

        // Extra trap fixture containing "Balsamic"
        var trap = new MenuItem
        {
            Id = 102,
            CategoryId = starters.Id,
            Category = starters,
            Slug = "balsamic-trap",
            NameEn = "Balsamic glazed shallots",
            NameAz = "Balzamik souslu soğan",
            DescriptionEn = "Roasted shallots finished in aged balsamic glaze.",
            DescriptionAz = "İllənmiş balzamik qlazurda qızardılmış şalot.",
            ImageUnsplashId = "1519077336050-4ca5cac9d64f",
            PrepMinutes = 10,
            DietTags = DietTags.Vegetarian,
            PriceUsd = 11.00m,
            PriceAzn = 19.00m,
            IsAvailable = true,
            SortOrder = 21
        };
        trap.NormalizedSearchText = SearchTextBuilder.Build(trap, starters);
        db.MenuItems.Add(trap);
        await db.SaveChangesAsync();

        SearchService service = CreateService(db);
        Result<SearchResponse> result = await service.SearchAsync(
            new SearchRequest { Q = "bal", Lang = "az" },
            Language.Az);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Single(result.Value.Items);
        Assert.Equal("halloumi", result.Value.Items[0].Slug);
        Assert.DoesNotContain(result.Value.Items, x => x.Slug == "salmon");        // contains "qizilbaliq"
        Assert.DoesNotContain(result.Value.Items, x => x.Slug == "salad");         // contains "balqabaq"
        Assert.DoesNotContain(result.Value.Items, x => x.Slug == "tomato");        // contains "balanced"
        Assert.DoesNotContain(result.Value.Items, x => x.Slug == "balsamic-trap"); // contains "balsamic"/"balzamik"
    }

    [Fact]
    public async Task SearchAsync_Vegetarian_MatchesTagAndScoresTagAboveDescriptionMention()
    {
        await using BrasaDbContext db = CreateSeededContext();
        MenuCategory fireCategory = await db.MenuCategories.FirstAsync(c => c.Slug == "from-the-fire");

        var descriptionOnlyDish = new MenuItem
        {
            Id = 103,
            CategoryId = fireCategory.Id,
            Category = fireCategory,
            Slug = "steak-with-sides",
            NameEn = "Charred rump steak",
            NameAz = "Közdə mal əti steyki",
            DescriptionEn = "Pairs well with vegetarian starter plates.",
            DescriptionAz = "Vegetarian başlanğıclarla uyğun gəlir.",
            ImageUnsplashId = "1546964124-0cce460f38ef",
            PrepMinutes = 20,
            DietTags = DietTags.None,
            PriceUsd = 35.00m,
            PriceAzn = 59.00m,
            IsAvailable = true,
            SortOrder = 22
        };
        descriptionOnlyDish.NormalizedSearchText = SearchTextBuilder.Build(descriptionOnlyDish, fireCategory);
        db.MenuItems.Add(descriptionOnlyDish);
        await db.SaveChangesAsync();

        SearchService service = CreateService(db);
        Result<SearchResponse> result = await service.SearchAsync(
            new SearchRequest { Q = "vegetarian", Lang = "en", Take = 20 },
            Language.En);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.True(result.Value.Total >= 7);

        int lastTagIndex = result.Value.Items
            .Select((item, idx) => (item, idx))
            .Last(x => x.item.MatchedIn == SearchMatchField.Tag).idx;

        int descIndex = result.Value.Items
            .Select((item, idx) => (item, idx))
            .Single(x => x.item.Slug == "steak-with-sides").idx;

        Assert.Equal(SearchMatchField.Description, result.Value.Items[descIndex].MatchedIn);
        Assert.True(lastTagIndex < descIndex, "Tag-matched Vegetarian dishes must rank higher than description-only mentions.");
    }

    [Fact]
    public async Task SearchAsync_Scoring_RanksNamePrefixOverNameOverTagOverCategoryOverDescription()
    {
        await using BrasaDbContext db = CreateEmptyContext();

        var normalCat = new MenuCategory
        {
            Id = 10,
            Slug = "mains",
            NameEn = "Main plates",
            NameAz = "Əsas yeməklər",
            IconKey = "flame",
            SortOrder = 1,
            IsActive = true
        };
        var spicyCat = new MenuCategory
        {
            Id = 11,
            Slug = "spicy-grill",
            NameEn = "Spicy grill",
            NameAz = "Acılı manqal",
            IconKey = "flame",
            SortOrder = 2,
            IsActive = true
        };
        db.MenuCategories.AddRange(normalCat, spicyCat);

        MenuItem MakeDish(int id, string slug, MenuCategory cat, string nameEn, string descEn, DietTags tags, decimal price)
        {
            var dish = new MenuItem
            {
                Id = id,
                CategoryId = cat.Id,
                Category = cat,
                Slug = slug,
                NameEn = nameEn,
                NameAz = nameEn,
                DescriptionEn = descEn,
                DescriptionAz = descEn,
                ImageUnsplashId = "1546964124-0cce460f38ef",
                PrepMinutes = 15,
                DietTags = tags,
                PriceUsd = price,
                PriceAzn = price * 1.7m,
                IsAvailable = true,
                SortOrder = id
            };
            dish.NormalizedSearchText = SearchTextBuilder.Build(dish, cat);
            return dish;
        }

        db.MenuItems.AddRange(
            MakeDish(1, "desc-hit", normalCat, "Garden potatoes", "Finished with spicy olive oil.", DietTags.None, 12m),
            MakeDish(2, "cat-hit", spicyCat, "Oak tenderloin", "Classic seared tenderloin cut.", DietTags.None, 40m),
            MakeDish(3, "tag-hit", normalCat, "Charred octopus", "Crisp tentacle over smoked potatoes.", DietTags.Spicy, 22m),
            MakeDish(4, "name-hit", normalCat, "Smoked spicy wings", "Glazed over hot oak embers.", DietTags.None, 16m),
            MakeDish(5, "prefix-hit", normalCat, "Spicy bone marrow", "Roasted split marrow bone.", DietTags.None, 18m));
        await db.SaveChangesAsync();

        SearchService service = CreateService(db);
        Result<SearchResponse> result = await service.SearchAsync(
            new SearchRequest { Q = "spicy", Lang = "en", Sort = SearchSortOption.Relevance, Take = 10 },
            Language.En);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal(5, result.Value.Total);

        Assert.Equal(
            new[] { "prefix-hit", "name-hit", "tag-hit", "cat-hit", "desc-hit" },
            result.Value.Items.Select(i => i.Slug).ToArray());

        Assert.Equal(
            new[]
            {
                SearchMatchField.Name,
                SearchMatchField.Name,
                SearchMatchField.Tag,
                SearchMatchField.Category,
                SearchMatchField.Description
            },
            result.Value.Items.Select(i => i.MatchedIn).ToArray());
    }

    [Fact]
    public async Task SearchAsync_SchwaHandlingAndValidation_MatchesEnginarEtAndRejectsSingleCharQuery()
    {
        await using BrasaDbContext db = CreateSeededContext();
        SearchService service = CreateService(db);

        // Search using exact Azerbaijani "ə" in 2-char token "ət" -> matches "Quzu ətli odun pidesi"
        Result<SearchResponse> etResult = await service.SearchAsync(
            new SearchRequest { Q = "ət", Lang = "az" },
            Language.Az);

        Assert.True(etResult.IsSuccess);
        Assert.Contains(etResult.Value!.Items, i => i.Slug == "flatbread");

        // Search using "enginar" (without ə) -> matches "Közləmə ənginar"
        Result<SearchResponse> artichokeResult = await service.SearchAsync(
            new SearchRequest { Q = "enginar", Lang = "az" },
            Language.Az);

        Assert.True(artichokeResult.IsSuccess);
        Assert.Contains(artichokeResult.Value!.Items, i => i.Slug == "artichoke");

        // Single-char "ə" query must fail validation cleanly with Azerbaijani error message
        Result<SearchResponse> invalidShort = await service.SearchAsync(
            new SearchRequest { Q = "ə", Lang = "az" },
            Language.Az);

        Assert.False(invalidShort.IsSuccess);
        Assert.Equal(ErrorKind.Validation, invalidShort.ErrorKind);
        Assert.True(invalidShort.ValidationErrors.ContainsKey("q"));
    }

    [Fact]
    public async Task SearchAsync_ZeroMatches_ReturnsUpToFivePopularDishes_And_SuggestReturnsMaxSixWithoutDescriptions()
    {
        await using BrasaDbContext db = CreateSeededContext();
        SearchService service = CreateService(db);

        // "kofte" does not exist in canonical 31 seeded dishes -> returns 5 popular fallback dishes
        Result<SearchResponse> emptySearch = await service.SearchAsync(
            new SearchRequest { Q = "kofte", Lang = "en" },
            Language.En);

        Assert.True(emptySearch.IsSuccess);
        Assert.Equal(0, emptySearch.Value!.Total);
        Assert.Empty(emptySearch.Value.Items);
        Assert.Equal(5, emptySearch.Value.Suggestions.Count);

        // Autocomplete "oak" matches > 6 dishes across names/descriptions; suggest returns max 6 lightweight items
        Result<SearchSuggestResponse> suggest = await service.SuggestAsync("közdə", Language.Az);

        Assert.True(suggest.IsSuccess);
        Assert.NotNull(suggest.Value);
        Assert.InRange(suggest.Value.Items.Count, 1, 6);
        Assert.Null(typeof(SearchAutocompleteItemDto).GetProperty("Description"));
    }

    [Fact]
    public async Task DietTagsRules_MeatAndFishHaveNoVegOrGf_PizzaAndNewDishesIndexedProperly()
    {
        await using BrasaDbContext db = CreateSeededContext();
        List<MenuItem> items = await db.MenuItems.OrderBy(m => m.Id).ToListAsync();

        Assert.Equal(31, items.Count);

        string[] meatAndFishNoDiet = { "ribeye", "picanha", "shortrib", "lamb", "chicken", "lobster", "salmon", "seabass", "salad" };
        foreach (string slug in meatAndFishNoDiet)
        {
            MenuItem dish = Assert.Single(items, i => i.Slug == slug);
            Assert.Equal(DietTags.None, dish.DietTags);
        }

        MenuItem octopus = Assert.Single(items, i => i.Slug == "octopus");
        Assert.Equal(DietTags.Spicy, octopus.DietTags);

        MenuItem flatbread = Assert.Single(items, i => i.Slug == "flatbread");
        Assert.Equal(DietTags.Spicy, flatbread.DietTags);

        MenuItem halloumi = Assert.Single(items, i => i.Slug == "halloumi");
        Assert.Equal(DietTags.Vegetarian, halloumi.DietTags);

        MenuItem pizza = Assert.Single(items, i => i.Slug == "pizza");
        Assert.Equal(DietTags.Vegetarian, pizza.DietTags);

        string[] expectedGfSlugs =
        {
            "artichoke", "tomato", "fruit", "cooler",
            "ember-bread", "mushrooms-polenta", "cauliflower-steak", "smoked-eggplant",
            "grilled-corn", "flourless-chocolate", "almond-orange-cake", "panna-cotta"
        };

        List<MenuItem> actualGf = items.Where(i => i.DietTags.HasFlag(DietTags.GlutenFree)).ToList();
        Assert.Equal(expectedGfSlugs.OrderBy(s => s), actualGf.Select(i => i.Slug).OrderBy(s => s));

        SearchService searchService = CreateService(db);
        Result<SearchResponse> gfSearch = await searchService.SearchAsync(
            new SearchRequest { Q = "qlutensiz", Lang = "az", Take = 30 },
            Language.Az);

        Assert.True(gfSearch.IsSuccess);
        Assert.Equal(expectedGfSlugs.Length, gfSearch.Value!.Total);
        Assert.DoesNotContain(gfSearch.Value.Items, x => meatAndFishNoDiet.Contains(x.Slug) || x.Slug is "octopus" or "flatbread" or "halloumi" or "pizza");
    }

    [Fact]
    public async Task SearchAsync_NewDishes_MatchAzerbaijaniQueriesWithoutDiacritics()
    {
        await using BrasaDbContext db = CreateSeededContext();
        SearchService service = CreateService(db);

        Result<SearchResponse> cornRes = await service.SearchAsync(new SearchRequest { Q = "qargidali", Lang = "az" }, Language.Az);
        Assert.True(cornRes.IsSuccess);
        Assert.Contains(cornRes.Value!.Items, i => i.Slug == "grilled-corn");

        Result<SearchResponse> eggplantRes = await service.SearchAsync(new SearchRequest { Q = "badimcan", Lang = "az" }, Language.Az);
        Assert.True(eggplantRes.IsSuccess);
        Assert.Contains(eggplantRes.Value!.Items, i => i.Slug == "smoked-eggplant");

        Result<SearchResponse> cauliRes = await service.SearchAsync(new SearchRequest { Q = "gul kelem", Lang = "az" }, Language.Az);
        Assert.True(cauliRes.IsSuccess);
        Assert.Contains(cauliRes.Value!.Items, i => i.Slug == "cauliflower-steak");

        Result<SearchResponse> breadRes = await service.SearchAsync(new SearchRequest { Q = "ember bread", Lang = "en" }, Language.En);
        Assert.True(breadRes.IsSuccess);
        SearchResultItemDto bread = Assert.Single(breadRes.Value!.Items, i => i.Slug == "ember-bread");
        Assert.Equal("/images/dishes/ember-bread.jpg", bread.ImageUrl);
        Assert.Equal(string.Empty, new Brasa.Domain.Entities.MenuItem { ImageUnsplashId = string.Empty }.ImageUrl);
    }

    private static SearchService CreateService(BrasaDbContext db)
    {
        var localization = new LocalizationService(new HttpContextAccessor(), TimeProvider.System);
        var validator = new SearchRequestValidator();
        return new SearchService(db, validator, localization);
    }

    private static BrasaDbContext CreateEmptyContext()
    {
        DbContextOptions<BrasaDbContext> options = new DbContextOptionsBuilder<BrasaDbContext>()
            .UseInMemoryDatabase($"BrasaSearchTest_{Guid.NewGuid():N}")
            .Options;

        return new BrasaDbContext(options);
    }

    private static BrasaDbContext CreateSeededContext()
    {
        BrasaDbContext db = CreateEmptyContext();
        db.Database.EnsureCreated();
        DatabaseSeeder.BackfillMenuSearchTextAsync(db).GetAwaiter().GetResult();
        return db;
    }
}
