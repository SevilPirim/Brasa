using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Brasa.Migrations
{
    /// <inheritdoc />
    public partial class FixDietTagsAddDishes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 1,
                column: "NormalizedSearchText",
                value: "burrata burrata charred tomato burrata ve kozde pomidor creamy artisan burrata served over blistered hearth tomatoes basil oil and flaky sea salt finished with toasted sourdough crumbs for gentle crunch kozde qizardilmis sirin pomidorlar teze reyhan yagi ve deniz duzu ile teqdim olunan qaymaqli burrata pendiri xirtildayan ocaq coreyi qirintilari ile tamamlanir starters baslangiclar starters vegetarian veg vegeterian");

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "DietTags", "NormalizedSearchText" },
                values: new object[] { 2, "octopus grilled octopus kozde qizardilmis sekkizayaq char grilled octopus tentacle glazed with smoked paprika oil over crushed fingerling potatoes brightened with preserved lemon and a touch of chili heat tustulenmis paprika yagi ile sirelenmis ve kozde qizardilmis zerif sekkizayaq ezilmis korpe kartof uzerinde teqdim olunur limon qabigi ve yungul aci biber notlari ile zenginlesdirilib starters baslangiclar starters spicy aci biber" });

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 3,
                column: "NormalizedSearchText",
                value: "artichoke ember roasted artichoke kozleme enginar whole globe artichoke roasted directly in white oak embers until tender at the heart paired with garlic herb aioli and charred lemon ag palid kozunde ozeyine qeder yumsaldilmis butov enginar sarimsaqli goyerti aioli sousu ve komurde qizarmis limonla servis edilir starters baslangiclar starters vegetarian veg vegeterian glutenfree gluten free qlutensiz");

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "DietTags", "NormalizedSearchText" },
                values: new object[] { 0, "salad ember chicken salad kozde toyuq salati hearth seared chicken breast sliced warm over crisp little gem lettuce shaved fennel and toasted pumpkin seeds tossed in a smoky mustard shallot dressing odun atesinde qizardilmis toyuq filesi xirtildayan kahi yarpaqlari suyud koku ve qovrulmus balqabaq tumlari ile birlesir tustulu xardal salot sousu ile hazirlanir starters baslangiclar starters" });

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 5,
                column: "NormalizedSearchText",
                value: "tomato heirloom tomato salad yerli pomidor salati sun ripened heirloom tomatoes dressed in cold pressed olive oil smoked sea water reduction and wild oregano clean bright and balanced by subtle woodsmoke gunesde yetismis etirli pomidorlar soyuq sixma zeytun yagi tustulenmis deniz suyu ve dag keklikotu ile teqdim edilir zerif odun tustusu etri ile balanslasdirilib starters baslangiclar starters vegetarian veg vegeterian glutenfree gluten free qlutensiz");

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 6,
                columns: new[] { "DietTags", "NormalizedSearchText" },
                values: new object[] { 1, "halloumi grilled halloumi kozde hallumi pendiri thick slices of halloumi seared on cast iron over glowing coals until golden and crisp edged finished with thyme blossom honey and crushed pistachios qizmar komur uzerinde cuqun tavada qizili qabiq baglayana qeder qizardilmis hallumi dilimleri keklikotu bali ve xirdalanmis puste ile tamamlanir starters baslangiclar starters vegetarian veg vegeterian" });

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 7,
                columns: new[] { "DietTags", "NormalizedSearchText" },
                values: new object[] { 0, "ribeye dry aged ribeye 400 g quru yetisdirilmis ribay steyki 400 q 35 day dry aged prime ribeye seared over white hot oak coals for a deep caramelized crust and marbled center rested with smoked sea salt and charred rosemary 35 gun quru yetisdirilmis secme ribay steyki ag palid komuru uzerinde karamellesmis qabiq ve sireli iclik alinana qeder bisirilir tustulu deniz duzu ve kozde rozmarinle dinceldilir from the fire odun atesinden from the fire" });

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 8,
                columns: new[] { "DietTags", "NormalizedSearchText" },
                values: new object[] { 0, "picanha picanha sliced dilimlenmis pikanya steyki classic south american rump cap grilled over open flame with its crisp fat cap intact then carved into tender ribbons served with bright house chimichurri xirtildayan yag qatini qoruyaraq aciq odun atesinde bisirilmis klassik pikanya kesimi nazik dilimlenir teravetli ev sayagi cimicurri sousu ile servis olunur from the fire odun atesinden from the fire" });

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 9,
                columns: new[] { "DietTags", "NormalizedSearchText" },
                values: new object[] { 0, "shortrib 12 hour short rib 12 saat bismis mal qabirgasi beef short rib smoked low and slow over fruitwood for twelve hours then glazed over the embers in dark espresso jus fork tender with rich deep smoke 12 saat meyve agaci tustusunde yavas yavas bisirilmis mal qabirgasi sonda kozde tund qehve siresi ile qlazurlanir cengelle dagilan yumsaqliga ve derin tustu dadina malikdir from the fire odun atesinden from the fire" });

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 10,
                columns: new[] { "DietTags", "NormalizedSearchText" },
                values: new object[] { 0, "lamb rack of lamb quzu qabirgasi herb crusted rack of lamb roasted over glowing hardwood coals for a rosy center and smoky char accompanied by roasted garlic jus and mint gremolata edviyyatli otlarla ortulmus quzu qabirgasi qizmar komur uzerinde cehrayi ve sireli qalacaq sekilde bisirilir kozlenmis sarimsaq sousu ve naneli qremolata ile teqdim edilir from the fire odun atesinden from the fire" });

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 11,
                column: "NormalizedSearchText",
                value: "chicken flame grilled chicken odun atesinde cuce half free range chicken brined in citrus and smoked paprika then flame kissed over oak embers for lacquered crisp skin served with charred shallot butter sitrus ve tustulu paprika sorabasinda saxlanilmis kend cucesi odun atesinde xirtildayan qabiqli olana qeder bisirilir kozde qizardilmis salot yagi ile servis olunur from the fire odun atesinden from the fire");

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 12,
                columns: new[] { "DietTags", "NormalizedSearchText" },
                values: new object[] { 1, "pizza wood fired pizza odun sobasi pizzasi 72 hour fermented sourdough crust blistered in our wood oven with crushed san marzano tomatoes and fior di latte finished with fresh basil and cold pressed olive oil 72 saat mayalandirilmis xemirden odun sobasinda bisirilmis ezilmis pomidor souslu ve fior di latte pendirli pizza teze reyhan ve zeytun yagi ile tamamlanir from the fire odun atesinden from the fire vegetarian veg vegeterian" });

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 13,
                column: "NormalizedSearchText",
                value: "flatbread lamb flatbread quzu etli odun pidesi hearth baked flatbread topped with spiced minced lamb charred sweet peppers sumac onions and whipped tahini yogurt folded hot from the stone deck das sobada bisirilmis nazik xemir uzerinde edviyyatli quzu qiymesi kozde sirin biber sumaxli sogan ve cirpilmis qatiq sousu ocaqdan cixan kimi isti servis edilir from the fire odun atesinden from the fire spicy aci biber");

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 14,
                columns: new[] { "DietTags", "NormalizedSearchText" },
                values: new object[] { 0, "lobster smoked lobster morels tustulenmis omar ve quzuqarni gobeleyi split atlantic lobster gently smoked over applewood embers and basted with wild morel brown butter delicate sweet shellfish balanced by earthy woodland smoke alma agaci kozunde yungulce tustulenmis omar vehsi quzuqarni gobelekli qizili kere yagi ile sirelenir zerif deniz dadi mese gobeleyi ve odun tustusu ile harmoniyada teqdim olunur sea denizden sea" });

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 15,
                columns: new[] { "DietTags", "NormalizedSearchText" },
                values: new object[] { 0, "salmon cedar plank salmon sidr taxtasinda qizilbaliq wild salmon fillet roasted slowly atop aromatic soaked cedar planks beside live hearth flames glazed with charred orange dill and toasted fennel seed canli ocaq alovunun yaninda etirli sidr taxtasi uzerinde yavas bisirilmis qizilbaliq filesi kozde portagal suyud ve qovrulmus razyana toxumu qlazuru ile hazirlanir sea denizden sea" });

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 16,
                columns: new[] { "DietTags", "NormalizedSearchText" },
                values: new object[] { 0, "seabass whole sea bass kozde butov deniz levreyi whole line caught sea bass stuffed with lemon thyme and fennel fronds grilled in an iron basket over white coals crispy skin with moist flaky flesh limon keklikotu ve suyudle doldurulmus butov deniz levreyi ag koz uzerinde demir tor icinde qizardilir xirtildayan derisi ve yumsaq sireli eti ile secilir sea denizden sea" });

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 17,
                column: "NormalizedSearchText",
                value: "choco smoked chocolate cake tustulenmis sokoladli tort warm dark chocolate ganache torte infused with subtle birch smoke and crowned with smoked sea salt caramel served alongside cool vanilla bean cream agcaqayin tustusu etri hopdurulmus isti tund sokoladli qanas tortu tustulu deniz duzlu karamel ile ortulur serin vanilli krem ile teqdim edilir desserts sirniyyatlar desserts vegetarian veg vegeterian");

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 18,
                column: "NormalizedSearchText",
                value: "tiramisu tiramisu tiramisu classic savoiardi biscuits soaked in dark roast espresso and aged rum layered with whipped mascarpone cream dusted generously with bitter dark cocoa tund qovrulmus espresso qehvesinde isladilmis savoyardi pecenyeleri zerif maskarpone kremi ile qat qat duzulur uzeri aci kakao tozu ile sepilir desserts sirniyyatlar desserts vegetarian veg vegeterian");

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 19,
                column: "NormalizedSearchText",
                value: "fruit ember roasted fruit kozde bismis meyveler seasonal stone fruit and figs blistered directly over dying oak coals until jammy and caramelized finished with cardamom syrup and whipped labneh sonmekde olan palid kozunde karamellesene qeder bisirilmis movsum meyveleri ve encir hil serbeti ve cirpilmis qaymaqla teqdim olunur desserts sirniyyatlar desserts vegetarian veg vegeterian glutenfree gluten free qlutensiz");

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 20,
                column: "NormalizedSearchText",
                value: "oldf smoked old fashioned tustulu old fashioned small batch bourbon stirred over hand carved ice with demerara syrup and aromatic bitters then smoked under charred oak silky warming and resinous boyuk buz parcasi uzerinde burbon qehveyi seker serbeti ve etirli bitterlerle qarisdirilaraq komurde yanmis palid tustusu altinda teqdim olunur drinks ickiler drinks");

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 21,
                column: "NormalizedSearchText",
                value: "spritz charred citrus spritz kozde sitrus spritsi flame caramelized blood orange and grapefruit cordial topped with crisp dry sparkling wine and bitter aperitivo bright effervescent and lightly smoky odun alovunda karamellesdirilmis qirmizi portagal ve qreypfrut serbeti quru kopuklu serab ve aperitivle birlesir teravetli ve yungul tustulu dada malikdir drinks ickiler drinks");

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 22,
                column: "NormalizedSearchText",
                value: "martini espresso martini espresso martini double shot hearth roasted espresso shaken cold with grain vodka coffee liqueur and roasted cacao nibs velvety crema with a crisp cocoa finish ikiqat espresso qehvesi taxil aragi qehve likoru ve qovrulmus kakao deneleri ile buzla calxalanir mexmeri kopuk ve zerif kakao sonlugu verir drinks ickiler drinks");

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 23,
                column: "NormalizedSearchText",
                value: "cooler hibiscus cooler 0 hibiskus serinlesdiricisi 0 cold brewed hibiscus petals infused with charred lime peel pomegranate molasses and sparkling botanical water vibrant crimson refreshment with zero alcohol soyuq demlenmis hibiskus lecekleri kozde laym qabigi narserab ve qazli bitki suyu ile qarisdirilir alkoqolsuz teravetli ve zengin yaqut rengli ickidir drinks ickiler drinks vegetarian veg vegeterian glutenfree gluten free qlutensiz");

            migrationBuilder.InsertData(
                table: "MenuItems",
                columns: new[] { "Id", "ApplicableOptionKind", "CategoryId", "CreatedAtUtc", "DeletedAtUtc", "DescriptionAz", "DescriptionEn", "DietTags", "ImageUnsplashId", "IsAvailable", "NameAz", "NameEn", "NormalizedSearchText", "PrepMinutes", "PriceAzn", "PriceUsd", "Slug", "SortOrder", "UpdatedAtUtc" },
                values: new object[,]
                {
                    { 24, null, 1, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "Qarğıdalı və noxud unundan odun sobasında bişirilmiş qlutensiz köz çörəyi. Çırpılmış kərə yağı və dəniz duzu ilə isti servis olunur.", "Blistered hearth bread baked from corn and chickpea flour and brushed with smoked cultured butter. Crisp at the edges with a warm, tender crumb.", 5, "", true, "Qlutensiz köz çörəyi", "Gluten-free ember bread", "ember bread gluten free ember bread qlutensiz koz coreyi blistered hearth bread baked from corn and chickpea flour and brushed with smoked cultured butter crisp at the edges with a warm tender crumb qargidali ve noxud unundan odun sobasinda bisirilmis qlutensiz koz coreyi cirpilmis kere yagi ve deniz duzu ile isti servis olunur starters baslangiclar starters vegetarian veg vegeterian glutenfree gluten free qlutensiz", 10, 15.00m, 9.00m, "ember-bread", 7, null },
                    { 25, null, 1, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "Kəklikotu və sarımsaq yağı ilə ağ palıd közündə qızardılmış meşə göbələkləri. Kremli qarğıdalı polentası üzərində isti təqdim edilir.", "Wild forest mushrooms blistered over white oak embers with thyme and garlic oil. Spooned over silky hearth-warmed heirloom corn polenta.", 5, "", true, "Polenta üzərində közdə göbələk", "Ember-roasted mushrooms on polenta", "mushrooms polenta ember roasted mushrooms on polenta polenta uzerinde kozde gobelek wild forest mushrooms blistered over white oak embers with thyme and garlic oil spooned over silky hearth warmed heirloom corn polenta keklikotu ve sarimsaq yagi ile ag palid kozunde qizardilmis mese gobelekleri kremli qargidali polentasi uzerinde isti teqdim edilir starters baslangiclar starters vegetarian veg vegeterian glutenfree gluten free qlutensiz", 14, 25.00m, 15.00m, "mushrooms-polenta", 8, null },
                    { 26, null, 2, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "Ağ palıd közündə qızılı və karamelləşmiş qabıq bağlayana qədər bişirilmiş qalın gül kələm steyki. Limonlu tahin sousu, küncüt və təzə göyərti ilə servis edilir.", "Thick hearth-roasted cauliflower slab seared over white oak coals until nutty and caramelized. Finished with lemon tahini cream, sesame, and torn garden herbs.", 5, "", true, "Közdə gül kələm steyki, tahin və göyərti", "Charred cauliflower steak, tahini & herbs", "cauliflower steak charred cauliflower steak tahini herbs kozde gul kelem steyki tahin ve goyerti thick hearth roasted cauliflower slab seared over white oak coals until nutty and caramelized finished with lemon tahini cream sesame and torn garden herbs ag palid kozunde qizili ve karamellesmis qabiq baglayana qeder bisirilmis qalin gul kelem steyki limonlu tahin sousu kuncut ve teze goyerti ile servis edilir from the fire odun atesinden from the fire vegetarian veg vegeterian glutenfree gluten free qlutensiz", 16, 32.00m, 19.00m, "cauliflower-steak", 8, null },
                    { 27, null, 2, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "Canlı közün içində yumşaq olana qədər bişirilmiş badımcan turşməzə narşərab, qovrulmuş qoz ləpəsi və təzə göyərti ilə təqdim olunur.", "Whole heirloom eggplant roasted directly inside glowing hardwood embers until silky, glazed with tart pomegranate molasses, toasted walnuts, and fresh herbs.", 5, "", true, "Tüstülü badımcan, qoz və nar", "Smoked eggplant, walnut & pomegranate", "smoked eggplant smoked eggplant walnut pomegranate tustulu badimcan qoz ve nar whole heirloom eggplant roasted directly inside glowing hardwood embers until silky glazed with tart pomegranate molasses toasted walnuts and fresh herbs canli kozun icinde yumsaq olana qeder bisirilmis badimcan tursmeze narserab qovrulmus qoz lepesi ve teze goyerti ile teqdim olunur from the fire odun atesinden from the fire vegetarian veg vegeterian glutenfree gluten free qlutensiz", 15, 30.00m, 18.00m, "smoked-eggplant", 9, null },
                    { 28, null, 2, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "Dənələri karamelləşənə qədər ağ közdə qızardılmış şirin qarğıdalı. Laym qabıqlı kərə yağı və yetişdirilmiş rəndələnmiş pendir ilə tamamlanır.", "Sweet golden corn charred over white oak coals to caramelize every kernel. Brushed with lime zest butter and dusted with aged sheep cheese.", 5, "", true, "Közləmə qarğıdalı, laym yağı və pendir", "Grilled corn, lime butter & cheese", "grilled corn grilled corn lime butter cheese kozleme qargidali laym yagi ve pendir sweet golden corn charred over white oak coals to caramelize every kernel brushed with lime zest butter and dusted with aged sheep cheese deneleri karamellesene qeder ag kozde qizardilmis sirin qargidali laym qabiqli kere yagi ve yetisdirilmis rendelenmis pendir ile tamamlanir from the fire odun atesinden from the fire vegetarian veg vegeterian glutenfree gluten free qlutensiz", 10, 20.00m, 12.00m, "grilled-corn", 10, null },
                    { 29, null, 4, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "Buğda unu istifadə edilmədən ağcaqayın tüstüsü ətri ilə hazırlanmış tünd şokolad tortu dəniz duzu və soyuq vanilli krem ilə servis olunur.", "Dense dark chocolate ganache torte baked completely wheat-flour free with gentle birch smoke, flaky sea salt, and chilled vanilla bean mascarpone.", 5, "1763208384514-9b8531d62ee6", true, "Unsuz tüstülü şokolad tortu", "Flourless smoked chocolate cake", "flourless chocolate flourless smoked chocolate cake unsuz tustulu sokolad tortu dense dark chocolate ganache torte baked completely wheat flour free with gentle birch smoke flaky sea salt and chilled vanilla bean mascarpone bugda unu istifade edilmeden agcaqayin tustusu etri ile hazirlanmis tund sokolad tortu deniz duzu ve soyuq vanilli krem ile servis olunur desserts sirniyyatlar desserts vegetarian veg vegeterian glutenfree gluten free qlutensiz", 10, 20.00m, 12.00m, "flourless-chocolate", 4, null },
                    { 30, null, 4, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "Qovrulmuş badam unu və bütöv portağaldan hazırlanan yumşaq qlutensiz tort ocaq istisində karamelləşdirilərək sitrus şərbəti ilə tamamlanır.", "Moist flourless sponge made from toasted almonds and simmered whole blood oranges, blistered at the hearth edge and glazed with citrus syrup.", 5, "", true, "Qovrulmuş badam və portağal tortu", "Burnt almond & orange cake", "almond orange cake burnt almond orange cake qovrulmus badam ve portagal tortu moist flourless sponge made from toasted almonds and simmered whole blood oranges blistered at the hearth edge and glazed with citrus syrup qovrulmus badam unu ve butov portagaldan hazirlanan yumsaq qlutensiz tort ocaq istisinde karamellesdirilerek sitrus serbeti ile tamamlanir desserts sirniyyatlar desserts vegetarian veg vegeterian glutenfree gluten free qlutensiz", 11, 19.00m, 11.00m, "almond-orange-cake", 5, null },
                    { 31, null, 4, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "Madagaskar vanili ilə hazırlanmış zərif qaymaqlı panna kotta odun közündə yüngül bişirilmiş böyürtkən və moruq sousu ilə təqdim edilir.", "Silky Madagascar vanilla bean cream set cool and completely gluten-free, crowned with blackberries and raspberries warmed beside live embers.", 5, "", true, "Vanilli panna kotta, közlənmiş giləmeyvələr", "Vanilla panna cotta, ember berries", "panna cotta vanilla panna cotta ember berries vanilli panna kotta kozlenmis gilemeyveler silky madagascar vanilla bean cream set cool and completely gluten free crowned with blackberries and raspberries warmed beside live embers madagaskar vanili ile hazirlanmis zerif qaymaqli panna kotta odun kozunde yungul bisirilmis boyurtken ve moruq sousu ile teqdim edilir desserts sirniyyatlar desserts vegetarian veg vegeterian glutenfree gluten free qlutensiz", 8, 17.00m, 10.00m, "panna-cotta", 6, null }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 24);

            migrationBuilder.DeleteData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 25);

            migrationBuilder.DeleteData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 26);

            migrationBuilder.DeleteData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 27);

            migrationBuilder.DeleteData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 28);

            migrationBuilder.DeleteData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 29);

            migrationBuilder.DeleteData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 30);

            migrationBuilder.DeleteData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 31);

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 1,
                column: "NormalizedSearchText",
                value: "");

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "DietTags", "NormalizedSearchText" },
                values: new object[] { 6, "" });

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 3,
                column: "NormalizedSearchText",
                value: "");

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "DietTags", "NormalizedSearchText" },
                values: new object[] { 4, "" });

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 5,
                column: "NormalizedSearchText",
                value: "");

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 6,
                columns: new[] { "DietTags", "NormalizedSearchText" },
                values: new object[] { 5, "" });

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 7,
                columns: new[] { "DietTags", "NormalizedSearchText" },
                values: new object[] { 4, "" });

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 8,
                columns: new[] { "DietTags", "NormalizedSearchText" },
                values: new object[] { 4, "" });

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 9,
                columns: new[] { "DietTags", "NormalizedSearchText" },
                values: new object[] { 4, "" });

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 10,
                columns: new[] { "DietTags", "NormalizedSearchText" },
                values: new object[] { 4, "" });

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 11,
                column: "NormalizedSearchText",
                value: "");

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 12,
                columns: new[] { "DietTags", "NormalizedSearchText" },
                values: new object[] { 0, "" });

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 13,
                column: "NormalizedSearchText",
                value: "");

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 14,
                columns: new[] { "DietTags", "NormalizedSearchText" },
                values: new object[] { 4, "" });

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 15,
                columns: new[] { "DietTags", "NormalizedSearchText" },
                values: new object[] { 4, "" });

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 16,
                columns: new[] { "DietTags", "NormalizedSearchText" },
                values: new object[] { 4, "" });

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 17,
                column: "NormalizedSearchText",
                value: "");

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 18,
                column: "NormalizedSearchText",
                value: "");

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 19,
                column: "NormalizedSearchText",
                value: "");

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 20,
                column: "NormalizedSearchText",
                value: "");

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 21,
                column: "NormalizedSearchText",
                value: "");

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 22,
                column: "NormalizedSearchText",
                value: "");

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 23,
                column: "NormalizedSearchText",
                value: "");
        }
    }
}
