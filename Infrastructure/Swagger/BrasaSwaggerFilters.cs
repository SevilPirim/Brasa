// File: Infrastructure/Swagger/BrasaSwaggerFilters.cs
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Xml.XPath;
using Brasa.Services.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Brasa.Infrastructure.Swagger;

/// <summary>
/// Displays the Bearer padlock icon exclusively on endpoints requiring authorization
/// and appends the required role/policy summary to the operation description.
/// </summary>
public sealed class AuthorizeOperationFilter : IOperationFilter
{
    /// <inheritdoc />
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        IReadOnlyList<object> attributes = context.MethodInfo.GetCustomAttributes(inherit: true)
            .Concat(context.MethodInfo.DeclaringType?.GetCustomAttributes(inherit: true) ?? Array.Empty<object>())
            .ToArray();

        bool allowAnonymous = attributes.OfType<AllowAnonymousAttribute>().Any();
        List<AuthorizeAttribute> authorizeAttrs = attributes.OfType<AuthorizeAttribute>().ToList();

        if (allowAnonymous || authorizeAttrs.Count == 0)
        {
            // Explicit empty security array overrides document-level SecurityRequirement so public endpoints render without locks.
            operation.Security = new List<OpenApiSecurityRequirement>();
            return;
        }

        operation.Security = new List<OpenApiSecurityRequirement>
        {
            new()
            {
                [new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference
                    {
                        Type = ReferenceType.SecurityScheme,
                        Id = "Bearer"
                    }
                }] = Array.Empty<string>()
            }
        };

        string[] roleDescriptions = authorizeAttrs
            .Select(FormatAuthorizeRequirement)
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        string authBanner = $"Requires Bearer authentication — {string.Join("; ", roleDescriptions)}.";
        operation.Description = string.IsNullOrWhiteSpace(operation.Description)
            ? authBanner
            : $"{operation.Description}\n\n{authBanner}";
    }

    private static string FormatAuthorizeRequirement(AuthorizeAttribute attr)
    {
        if (!string.IsNullOrWhiteSpace(attr.Policy))
        {
            return attr.Policy switch
            {
                "SuperAdminOnly" => "Required role: SuperAdmin",
                "AdminOnly" => "Required role: Admin or SuperAdmin",
                "CustomerOnly" => "Required role: Customer",
                _ => $"Policy: {attr.Policy}"
            };
        }

        return !string.IsNullOrWhiteSpace(attr.Roles)
            ? $"Required role: {attr.Roles}"
            : "Required role: Any authenticated user (Customer, Admin, or SuperAdmin)";
    }
}

/// <summary>
/// Adds or enriches the optional <c>?lang=en|az</c> query parameter across Swagger operations.
/// </summary>
public sealed class LangParameterFilter : IOperationFilter
{
    /// <inheritdoc />
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        operation.Parameters ??= new List<OpenApiParameter>();

        OpenApiParameter? existing = operation.Parameters.FirstOrDefault(p =>
            p.In == ParameterLocation.Query &&
            string.Equals(p.Name, "lang", StringComparison.OrdinalIgnoreCase));

        var langSchema = new OpenApiSchema
        {
            Type = "string",
            Enum = new List<IOpenApiAny>
            {
                new OpenApiString("en"),
                new OpenApiString("az")
            },
            Default = new OpenApiString("en")
        };

        if (existing is not null)
        {
            existing.Schema = langSchema;
            if (string.IsNullOrWhiteSpace(existing.Description))
            {
                existing.Description = "Response language and currency locale (en = English / USD, az = Azerbaijani / AZN).";
            }
            return;
        }

        operation.Parameters.Add(new OpenApiParameter
        {
            Name = "lang",
            In = ParameterLocation.Query,
            Required = false,
            Description = "Response language and currency locale (en = English / USD, az = Azerbaijani / AZN).",
            Schema = langSchema
        });
    }
}

/// <summary>
/// Documents the optional <c>X-Cart-Token</c> guest cart GUID header on shopping cart and auth merge endpoints.
/// </summary>
public sealed class CartTokenHeaderFilter : IOperationFilter
{
    /// <inheritdoc />
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        string routePath = context.ApiDescription.RelativePath ?? string.Empty;
        bool isCartEndpoint = routePath.StartsWith("api/cart", StringComparison.OrdinalIgnoreCase);
        bool isAuthMergeEndpoint =
            routePath.Equals("api/auth/register", StringComparison.OrdinalIgnoreCase) ||
            routePath.Equals("api/auth/login", StringComparison.OrdinalIgnoreCase);

        if (!isCartEndpoint && !isAuthMergeEndpoint)
        {
            return;
        }

        operation.Parameters ??= new List<OpenApiParameter>();

        OpenApiParameter? existing = operation.Parameters.FirstOrDefault(p =>
            p.In == ParameterLocation.Header &&
            string.Equals(p.Name, "X-Cart-Token", StringComparison.OrdinalIgnoreCase));

        var headerSchema = new OpenApiSchema
        {
            Type = "string",
            Format = "uuid"
        };

        string description = isAuthMergeEndpoint
            ? "Optional anonymous cart GUID to automatically merge guest cart lines into your account on sign-in/register."
            : "Guest cart GUID token issued on first cart action. Optional when signed in with Bearer JWT.";

        if (existing is not null)
        {
            existing.Schema = headerSchema;
            if (string.IsNullOrWhiteSpace(existing.Description))
            {
                existing.Description = description;
            }
            return;
        }

        operation.Parameters.Add(new OpenApiParameter
        {
            Name = "X-Cart-Token",
            In = ParameterLocation.Header,
            Required = false,
            Description = description,
            Schema = headerSchema
        });
    }
}

/// <summary>
/// Populates OpenAPI examples from XML <c>&lt;example&gt;</c> comments and provides rich
/// realistic bilingual (English + Azerbaijani) request DTO examples across all API groups.
/// </summary>
public sealed class BrasaRequestExampleSchemaFilter : ISchemaFilter
{
    private static readonly IReadOnlyDictionary<Type, Func<IOpenApiAny>> RequestExamples =
        new Dictionary<Type, Func<IOpenApiAny>>
        {
            [typeof(RegisterRequest)] = () => Obj(
                ("email", "leyla.aliyev@example.com"),
                ("password", "BrasaGuest#2026"),
                ("fullName", "Leyla Əliyeva"),
                ("phone", "+994503214567"),
                ("language", "Az")),

            [typeof(LoginRequest)] = () => Obj(
                ("email", "aysel@brasa.test"),
                ("password", "Customer#2025")),

            [typeof(RefreshRequest)] = () => Obj(
                ("refreshToken", "paste-refresh-token-from-login-response")),

            [typeof(LogoutRequest)] = () => Obj(
                ("refreshToken", "optional-refresh-token-or-null-to-revoke-all")),

            [typeof(ChangePasswordRequest)] = () => Obj(
                ("currentPassword", "Customer#2025"),
                ("newPassword", "NewBrasa#2026")),

            [typeof(UpdateMeRequest)] = () => Obj(
                ("fullName", "Aysel Hüseynova"),
                ("phone", "+994505551122"),
                ("language", "Az"),
                ("marketingOptIn", true),
                ("notes", "Window table near the open fire when available."),
                ("avatarUrl", "https://images.unsplash.com/photo-1494790108377-be9c29b29330?w=400")),

            [typeof(AddCartItemRequest)] = () => new OpenApiObject
            {
                ["menuItemId"] = new OpenApiInteger(7),
                ["quantity"] = new OpenApiInteger(1),
                ["note"] = new OpenApiString("Az duzlu, kənarları yaxşı qızarmış (Sear heavy crust)"),
                ["donenessOptionId"] = new OpenApiInteger(2),
                ["sideOptionId"] = new OpenApiInteger(5),
                ["addOnOptionIds"] = new OpenApiArray { new OpenApiInteger(8) }
            },

            [typeof(UpdateCartItemRequest)] = () => new OpenApiObject
            {
                ["quantity"] = new OpenApiInteger(2),
                ["note"] = new OpenApiString("Medium rare with extra herb salt"),
                ["donenessOptionId"] = new OpenApiInteger(2),
                ["sideOptionId"] = new OpenApiInteger(7),
                ["addOnOptionIds"] = new OpenApiArray { new OpenApiInteger(8), new OpenApiInteger(10) }
            },

            [typeof(AddGiftCardRequest)] = () => Obj(
                ("useDefaultAmount", true),
                ("quantity", 1),
                ("note", "Ad günün mübarək! — Happy Birthday at BRASA")),

            [typeof(SetCartOptionsRequest)] = () => Obj(
                ("orderType", "Delivery"),
                ("tipPercent", 10)),

            [typeof(CheckoutRequest)] = () => Obj(
                ("orderType", "Delivery"),
                ("tipPercent", 10),
                ("customerName", "Leyla Əliyeva"),
                ("phone", "+994503214567"),
                ("address", "18 Nizami küçəsi, Bakı (Sahil metrosu yaxınlığı)"),
                ("notes", "Qapıda zəng edin / Ring doorbell"),
                ("paymentMethod", "CardOnDelivery")),

            [typeof(UpdateCustomerProfileRequest)] = () => Obj(
                ("fullName", "Aysel Huseynova"),
                ("phone", "+994504442233"),
                ("language", "Az"),
                ("marketingOptIn", true),
                ("notes", "Açıq közə yaxın sakit masa (Quiet booth preferred)")),

            [typeof(SaveCustomerAddressRequest)] = () => Obj(
                ("label", "Ev / Home"),
                ("line1", "44 Neftçilər prospekti"),
                ("line2", "Mənzil 12, 4-cü mərtəbə"),
                ("instructions", "Mühafizəyə zəng edin"),
                ("latitude", 40.3698),
                ("longitude", 49.8407),
                ("isDefault", true)),

            [typeof(UpdateAvatarRequest)] = () => Obj(
                ("avatarUrl", "https://images.unsplash.com/photo-1534528741775-53994a69daeb?w=400")),

            [typeof(CreateMyReservationRequest)] = () => Obj(
                ("date", DateOnly.FromDateTime(DateTime.UtcNow.AddDays(3)).ToString("yyyy-MM-dd")),
                ("timeSlot", "19:30"),
                ("guests", 4),
                ("area", "MainHall"),
                ("isCounterTasting", false),
                ("occasion", "İldönümü / Anniversary"),
                ("requests", "Köz ocağına baxan masa xahiş edirik")),

            [typeof(CancelMyReservationRequest)] = () => Obj(
                ("reason", "Səfər planlarımız dəyişdi / Travel plans rescheduled.")),

            [typeof(CancelMyOrderRequest)] = () => Obj(
                ("reason", "Yanlış ünvan seçildi / Selected wrong delivery address.")),

            [typeof(UpsertMyReviewRequest)] = () => Obj(
                ("rating", 5),
                ("comment", "40 günlük dry-aged ribeye və sümük iliyi yağı Bakıda əvəzsiz idi! Amazing fire-kissed crust and attentive hospitality."),
                ("visitDate", DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1)).ToString("yyyy-MM-dd"))),

            [typeof(CreateReviewReplyRequest)] = () => Obj(
                ("body", "Təşəkkür edirik! Sizi yenidən BRASA-da qarşılamaqdan məmnun olarıq. / Thank you for dining with us!")),

            [typeof(CreateReservationRequest)] = () => Obj(
                ("date", DateOnly.FromDateTime(DateTime.UtcNow.AddDays(3)).ToString("yyyy-MM-dd")),
                ("timeSlot", "19:00"),
                ("guests", 4),
                ("area", "MainHall"),
                ("isCounterTasting", false),
                ("guestName", "Rəşad Məmmədov"),
                ("contact", "+994507778899"),
                ("occasion", "Business Dinner"),
                ("requests", "Gluten-free menu notes requested")),

            [typeof(CancelReservationRequest)] = () => Obj(
                ("code", "BR-4921"),
                ("contact", "+994507778899")),

            [typeof(OrderQuoteRequest)] = () => new OpenApiObject
            {
                ["orderType"] = new OpenApiString("Delivery"),
                ["tipPercent"] = new OpenApiInteger(10),
                ["items"] = new OpenApiArray
                {
                    new OpenApiObject
                    {
                        ["menuItemId"] = new OpenApiInteger(7),
                        ["quantity"] = new OpenApiInteger(1),
                        ["donenessOptionId"] = new OpenApiInteger(2),
                        ["sideOptionId"] = new OpenApiInteger(5),
                        ["addOnOptionIds"] = new OpenApiArray { new OpenApiInteger(8) }
                    }
                },
                ["giftCardQuantity"] = new OpenApiInteger(1)
            },

            [typeof(CreateOrderRequest)] = () => new OpenApiObject
            {
                ["orderType"] = new OpenApiString("Delivery"),
                ["tipPercent"] = new OpenApiInteger(10),
                ["customerName"] = new OpenApiString("Fərid Quliyev"),
                ["customerPhone"] = new OpenApiString("+994509991122"),
                ["customerEmail"] = new OpenApiString("farid@example.com"),
                ["deliveryAddress"] = new OpenApiString("28 May küçəsi 14, Bakı"),
                ["deliveryNotes"] = new OpenApiString("Intercom 14B"),
                ["items"] = new OpenApiArray
                {
                    new OpenApiObject
                    {
                        ["menuItemId"] = new OpenApiInteger(7),
                        ["quantity"] = new OpenApiInteger(1),
                        ["donenessOptionId"] = new OpenApiInteger(2),
                        ["sideOptionId"] = new OpenApiInteger(5),
                        ["addOnOptionIds"] = new OpenApiArray { new OpenApiInteger(8) }
                    }
                },
                ["giftCardQuantity"] = new OpenApiInteger(0)
            },

            [typeof(SubmitReviewRequest)] = () => Obj(
                ("authorName", "Nərmin Kərimova"),
                ("rating", 5),
                ("comment", "Palıd közündə hazırlanan ətlər və xidmət səviyyəsi mükəmməl idi."),
                ("visitDate", DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-2)).ToString("yyyy-MM-dd"))),

            [typeof(SubmitContactRequest)] = () => Obj(
                ("name", "Tural Vəliyev"),
                ("contact", "tural@example.com"),
                ("subject", "Özəl axşam yeməyi / Private dining inquiry"),
                ("message", "10 nəfərlik qonaqlıq üçün menyu və tarix detalları haqqında məlumat almaq istərdik.")),

            [typeof(SubscribeNewsletterRequest)] = () => Obj(
                ("email", "guest.baku@example.com")),

            [typeof(AdminCreateReservationRequest)] = () => Obj(
                ("date", DateOnly.FromDateTime(DateTime.UtcNow.AddDays(4)).ToString("yyyy-MM-dd")),
                ("timeSlot", "20:00"),
                ("guests", 6),
                ("area", "Terrace"),
                ("isCounterTasting", false),
                ("guestName", "Elçin Babayev"),
                ("contact", "+994558887766"),
                ("occasion", "VIP Hosting"),
                ("requests", "Sommelier wine pairing prepared"),
                ("staffNotes", "Confirmed by host desk phone call")),

            [typeof(UpdateAdminReservationStatusRequest)] = () => Obj(
                ("status", "Completed"),
                ("reason", "Guest seated on time")),

            [typeof(ReassignReservationTableRequest)] = () => Obj(
                ("tableId", 7),
                ("staffNotes", "Moved to T4 booth near hearth window")),

            [typeof(AdminCancelReasonRequest)] = () => Obj(
                ("reason", "Guest called reception to cancel")),

            [typeof(ReviewModerationNoteRequest)] = () => Obj(
                ("note", "Verified dining visit BR-904210.")),

            [typeof(UpdateReviewAdminNoteRequest)] = () => Obj(
                ("adminNote", "VIP counter tasting guest — approved by floor manager.")),

            [typeof(BulkReviewModerationRequest)] = () => new OpenApiObject
            {
                ["ids"] = new OpenApiArray { new OpenApiInteger(10), new OpenApiInteger(11) },
                ["action"] = new OpenApiString("Approve"),
                ["note"] = new OpenApiString("Batch verified")
            },

            [typeof(SaveMenuCategoryApiRequest)] = () => Obj(
                ("slug", "hearth-sides"),
                ("nameEn", "Hearth Sides"),
                ("nameAz", "Ocaq Qarnirləri"),
                ("descriptionEn", "Cast-iron sides finished in oak embers."),
                ("descriptionAz", "Palıd közündə hazırlanan qarnirlər."),
                ("iconKey", "flame"),
                ("sortOrder", 6),
                ("isActive", true)),

            [typeof(SaveMenuItemApiRequest)] = () => new OpenApiObject
            {
                ["categoryId"] = new OpenApiInteger(2),
                ["slug"] = new OpenApiString("oak-lamb-ribs"),
                ["nameEn"] = new OpenApiString("Oak-fired lamb ribs"),
                ["nameAz"] = new OpenApiString("Palıd közündə quzu qabırğası"),
                ["descriptionEn"] = new OpenApiString("Slow-smoked Azerbaijani lamb ribs glazed with pomegranate molasses."),
                ["descriptionAz"] = new OpenApiString("Narşərab şirəsi ilə palıd közündə bişirilmiş quzu qabırğası."),
                ["imageUnsplashId"] = new OpenApiString("1544025162-d76694265947"),
                ["prepMinutes"] = new OpenApiInteger(24),
                ["priceUsd"] = new OpenApiDouble(44.00),
                ["priceAzn"] = new OpenApiDouble(75.00),
                ["dietTags"] = new OpenApiString("None"),
                ["applicableOptionKind"] = new OpenApiString("Meat"),
                ["isAvailable"] = new OpenApiBoolean(true),
                ["isFeatured"] = new OpenApiBoolean(false),
                ["sortOrder"] = new OpenApiInteger(10),
                ["optionLinks"] = new OpenApiArray
                {
                    new OpenApiObject
                    {
                        ["menuItemOptionId"] = new OpenApiInteger(2),
                        ["isDefault"] = new OpenApiBoolean(true),
                        ["sortOrder"] = new OpenApiInteger(1)
                    },
                    new OpenApiObject
                    {
                        ["menuItemOptionId"] = new OpenApiInteger(8),
                        ["isDefault"] = new OpenApiBoolean(false),
                        ["sortOrder"] = new OpenApiInteger(2)
                    }
                }
            },

            [typeof(ReorderIdsRequest)] = () => new OpenApiObject
            {
                ["items"] = new OpenApiArray
                {
                    new OpenApiObject { ["id"] = new OpenApiInteger(1), ["sortOrder"] = new OpenApiInteger(1) },
                    new OpenApiObject { ["id"] = new OpenApiInteger(2), ["sortOrder"] = new OpenApiInteger(2) }
                }
            },

            [typeof(UpdateAboutSectionApiRequest)] = () => Obj(
                ("titleEn", "Born Over White Oak Embers"),
                ("titleAz", "Ağ Palıd Közündən Doğulan Dad"),
                ("subtitleEn", "Open-fire hearth cuisine in the heart of Baku"),
                ("subtitleAz", "Bakının mərkəzində açıq köz mətbəxi"),
                ("storyParagraph1En", "At BRASA, every cut begins over seasoned white oak and fruitwood embers."),
                ("storyParagraph1Az", "BRASA-da hər bir kəsim yetişdirilmiş ağ palıd və meyvə ağacı közü üzərində hazırlanır."),
                ("storyParagraph2En", "Dry-aged in-house for 35 to 45 days and basted with roasted bone-marrow butter."),
                ("storyParagraph2Az", "35-45 gün ərzində xüsusi kameralarda yetişdirilir və sümük iliyi yağı ilə tamamlanır."),
                ("storyParagraph3En", "Paired with seasonal Caspian seafood, charred greens, and cellar selections."),
                ("storyParagraph3Az", "Mövsümi Xəzər dəniz məhsulları, közlənmiş tərəvəzlər və seçilmiş şərablarla təqdim olunur."),
                ("philosophyEn", "Honest fire, patient aging, warm hospitality."),
                ("philosophyAz", "Təmiz od, səbirli yetişdirmə, səmimi qonaqpərvərlik."),
                ("chefName", "Tural Mammadov"),
                ("chefRoleEn", "Executive Hearth Chef"),
                ("chefRoleAz", "Baş Köz Aşpazı"),
                ("chefQuoteEn", "Smoke should frame the ingredient, never hide it."),
                ("chefQuoteAz", "Tüstü inqrediyenti gizlətməməli, əksinə vurğulamalıdır."),
                ("primaryImageUrl", "https://images.unsplash.com/photo-1544025162-d76694265947?w=1200"),
                ("secondaryImageUrl", "https://images.unsplash.com/photo-1517248135467-4c7edcad34c4?w=1200"),
                ("chefImageUrl", "https://images.unsplash.com/photo-1583394293214-28ded15ee548?w=900")),

            [typeof(RestaurantInfoApiModel)] = () => Obj(
                ("brandName", "BRASA"),
                ("addressEn", "18 Neftchilar Avenue, Baku, Azerbaijan"),
                ("addressAz", "Neftçilər prospekti 18, Bakı, Azərbaycan"),
                ("phone", "+994 12 555 01 99"),
                ("email", "reservations@brasa.az"),
                ("workingHoursEn", "Daily 12:00 – 23:30 (Kitchen last order 22:30)"),
                ("workingHoursAz", "Hər gün 12:00 – 23:30 (Mətbəx son sifariş 22:30)"),
                ("openingTime", "12:00:00"),
                ("kitchenClosingTime", "22:30:00"),
                ("closingTime", "23:30:00"),
                ("latitude", 40.3698),
                ("longitude", 49.8407),
                ("mapZoom", 15),
                ("instagramUrl", "https://instagram.com/brasa.baku"),
                ("taglineEn", "Open-Fire Hearth & Dry-Aged Steakhouse"),
                ("taglineAz", "Açıq Köz & Dry-Aged Steyk-haus")),

            [typeof(SaveAboutStatApiRequest)] = () => Obj(
                ("value", "900°F"),
                ("labelEn", "Oak Ember Sear"),
                ("labelAz", "Palıd Közü İstiliyi"),
                ("unitEn", "White Oak"),
                ("unitAz", "Ağ Palıd"),
                ("sortOrder", 5)),

            [typeof(UpdateGiftCardStatusRequest)] = () => Obj(
                ("status", "Active")),

            [typeof(UpdateAdminSettingsRequest)] = () => new OpenApiObject
            {
                ["settings"] = new OpenApiArray
                {
                    new OpenApiObject
                    {
                        ["key"] = new OpenApiString("DeliveryEtaMinutes"),
                        ["value"] = new OpenApiString("45")
                    }
                }
            },

            [typeof(CreateAdminUserRequest)] = () => Obj(
                ("email", "floor.manager@brasa.test"),
                ("fullName", "Orxan Əhmədov"),
                ("temporaryPassword", "TempPass#2026"),
                ("role", "Admin"),
                ("language", "Az")),

            [typeof(ChangeUserRoleRequest)] = () => Obj(
                ("role", "Customer")),

            [typeof(SetAccountActiveRequest)] = () => Obj(
                ("isActive", false),
                ("reason", "Temporary operational suspension")),

            [typeof(ResetAdminPasswordRequest)] = () => Obj(
                ("newTemporaryPassword", "ResetPass#2026")),

            [typeof(SearchRequest)] = () => Obj(
                ("q", "tustulenmis"),
                ("lang", "az"),
                ("category", "from-the-fire"),
                ("vegetarian", false),
                ("spicy", false),
                ("glutenFree", false),
                ("maxPrice", 90.00),
                ("sort", "Relevance"),
                ("take", 12)),

            [typeof(SearchResponse)] = () => new OpenApiObject
            {
                ["query"] = new OpenApiString("tustulenmis"),
                ["total"] = new OpenApiInteger(2),
                ["items"] = new OpenApiArray
                {
                    new OpenApiObject
                    {
                        ["id"] = new OpenApiInteger(14),
                        ["slug"] = new OpenApiString("lobster"),
                        ["name"] = new OpenApiString("Tüstülənmiş omar və quzuqarnı göbələyi"),
                        ["description"] = new OpenApiString("Alma ağacı közündə yüngülcə tüstülənmiş omar."),
                        ["categoryId"] = new OpenApiInteger(3),
                        ["categoryName"] = new OpenApiString("Dənizdən"),
                        ["imageUrl"] = new OpenApiString("https://images.unsplash.com/photo-1593854989775-ae5e4d9e49e9?w=900&q=80&auto=format&fit=crop"),
                        ["price"] = new OpenApiDouble(92.00),
                        ["currencySymbol"] = new OpenApiString("₼"),
                        ["prepMinutes"] = new OpenApiInteger(20),
                        ["dietTags"] = new OpenApiArray(),
                        ["isAvailable"] = new OpenApiBoolean(true),
                        ["matchedIn"] = new OpenApiString("name")
                    },
                    new OpenApiObject
                    {
                        ["id"] = new OpenApiInteger(7),
                        ["slug"] = new OpenApiString("ribeye"),
                        ["name"] = new OpenApiString("Dry-aged ribeye 400 g"),
                        ["description"] = new OpenApiString("35-day dry-aged prime ribeye seared over white-hot oak coals."),
                        ["categoryId"] = new OpenApiInteger(2),
                        ["categoryName"] = new OpenApiString("From the fire"),
                        ["imageUrl"] = new OpenApiString("https://images.unsplash.com/photo-1546964124-0cce460f38ef?w=900&q=80&auto=format&fit=crop"),
                        ["price"] = new OpenApiDouble(48.00),
                        ["currencySymbol"] = new OpenApiString("$"),
                        ["prepMinutes"] = new OpenApiInteger(25),
                        ["dietTags"] = new OpenApiArray(),
                        ["isAvailable"] = new OpenApiBoolean(true),
                        ["matchedIn"] = new OpenApiString("description")
                    }
                },
                ["suggestions"] = new OpenApiArray(),
                ["categories"] = new OpenApiArray
                {
                    new OpenApiObject
                    {
                        ["id"] = new OpenApiInteger(2),
                        ["name"] = new OpenApiString("Odun atəşindən"),
                        ["count"] = new OpenApiInteger(1)
                    },
                    new OpenApiObject
                    {
                        ["id"] = new OpenApiInteger(3),
                        ["name"] = new OpenApiString("Dənizdən"),
                        ["count"] = new OpenApiInteger(1)
                    }
                }
            },

            [typeof(SearchSuggestResponse)] = () => new OpenApiObject
            {
                ["query"] = new OpenApiString("rib"),
                ["items"] = new OpenApiArray
                {
                    new OpenApiObject
                    {
                        ["id"] = new OpenApiInteger(7),
                        ["slug"] = new OpenApiString("ribeye"),
                        ["name"] = new OpenApiString("Dry-aged ribeye 400 g / Quru yetişdirilmiş ribay steyki (400 q)"),
                        ["categoryName"] = new OpenApiString("From the fire"),
                        ["price"] = new OpenApiDouble(48.00),
                        ["currencySymbol"] = new OpenApiString("$")
                    }
                }
            }
        };

    private readonly XPathNavigator? _navigator;

    /// <summary>
    /// Initializes a new <see cref="BrasaRequestExampleSchemaFilter"/> from XML documentation comments.
    /// </summary>
    public BrasaRequestExampleSchemaFilter(string xmlDocPath)
    {
        if (System.IO.File.Exists(xmlDocPath))
        {
            var document = new XPathDocument(xmlDocPath);
            _navigator = document.CreateNavigator();
        }
    }

    /// <inheritdoc />
    public void Apply(OpenApiSchema schema, SchemaFilterContext context)
    {
        if (context.MemberInfo is null && RequestExamples.TryGetValue(context.Type, out Func<IOpenApiAny>? factory))
        {
            schema.Example = factory();
            return;
        }

        if (_navigator is null || context.MemberInfo is not PropertyInfo prop || prop.DeclaringType is null)
        {
            return;
        }

        string memberName = $"P:{prop.DeclaringType.FullName?.Replace('+', '.')}.{prop.Name}";
        XPathNavigator? exampleNode = _navigator.SelectSingleNode(
            $"/doc/members/member[@name='{memberName}']/example");

        if (exampleNode is null || string.IsNullOrWhiteSpace(exampleNode.Value))
        {
            return;
        }

        string raw = exampleNode.Value.Trim();
        if (prop.PropertyType == typeof(bool) || prop.PropertyType == typeof(bool?))
        {
            if (bool.TryParse(raw, out bool b))
            {
                schema.Example = new OpenApiBoolean(b);
                return;
            }
        }

        if (prop.PropertyType == typeof(int) || prop.PropertyType == typeof(int?))
        {
            if (int.TryParse(raw, out int i))
            {
                schema.Example = new OpenApiInteger(i);
                return;
            }
        }

        schema.Example = new OpenApiString(raw);
    }

    private static OpenApiObject Obj(params (string Key, object Value)[] pairs)
    {
        var obj = new OpenApiObject();
        foreach ((string key, object val) in pairs)
        {
            obj[key] = val switch
            {
                bool b => new OpenApiBoolean(b),
                int i => new OpenApiInteger(i),
                double d => new OpenApiDouble(d),
                decimal m => new OpenApiDouble((double)m),
                _ => new OpenApiString(val?.ToString() ?? string.Empty)
            };
        }
        return obj;
    }
}

/// <summary>
/// Attaches bilingual (AZ + EN) parameter examples and OpenAPI constraints on <c>/api/search</c> endpoints.
/// </summary>
public sealed class SearchParameterExamplesFilter : IOperationFilter
{
    /// <inheritdoc />
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        string routePath = context.ApiDescription.RelativePath ?? string.Empty;
        if (!routePath.StartsWith("api/search", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        operation.Parameters ??= new List<OpenApiParameter>();
        bool isSuggest = routePath.Equals("api/search/suggest", StringComparison.OrdinalIgnoreCase);

        foreach (OpenApiParameter param in operation.Parameters)
        {
            if (param.In != ParameterLocation.Query)
            {
                continue;
            }

            switch (param.Name.ToLowerInvariant())
            {
                case "q":
                    param.Required = !isSuggest;
                    param.Schema.MinLength = isSuggest ? 1 : 2;
                    param.Schema.MaxLength = 60;
                    param.Examples = new Dictionary<string, OpenApiExample>
                    {
                        ["az-tustulenmis"] = new()
                        {
                            Summary = "AZ (diacritic-free): Tüstülənmiş yeməklər",
                            Value = new OpenApiString(isSuggest ? "tustu" : "tustulenmis")
                        },
                        ["az-enginar"] = new()
                        {
                            Summary = "AZ (ə letter): Közləmə ənginar",
                            Value = new OpenApiString("ənginar")
                        },
                        ["en-ribeye"] = new()
                        {
                            Summary = "EN: Wood-fired ribeye",
                            Value = new OpenApiString(isSuggest ? "rib" : "ribeye")
                        },
                        ["en-vegetarian"] = new()
                        {
                            Summary = "EN: Vegetarian tag match",
                            Value = new OpenApiString("vegetarian")
                        }
                    };
                    break;

                case "category":
                    param.Examples = new Dictionary<string, OpenApiExample>
                    {
                        ["slug"] = new() { Summary = "Category slug", Value = new OpenApiString("from-the-fire") },
                        ["az-name"] = new() { Summary = "AZ category name", Value = new OpenApiString("Odun atəşindən") },
                        ["en-name"] = new() { Summary = "EN category name", Value = new OpenApiString("Sea") }
                    };
                    break;

                case "take":
                    param.Schema.Minimum = 1;
                    param.Schema.Maximum = 30;
                    param.Schema.Default = new OpenApiInteger(12);
                    break;

                case "maxprice":
                    param.Schema.Minimum = 0.01m;
                    param.Examples = new Dictionary<string, OpenApiExample>
                    {
                        ["azn"] = new() { Summary = "AZN ceiling (with lang=az)", Value = new OpenApiDouble(65.00) },
                        ["usd"] = new() { Summary = "USD ceiling (with lang=en)", Value = new OpenApiDouble(40.00) }
                    };
                    break;
            }
        }
    }
}
