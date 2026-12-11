// File: Areas/Admin/Services/AdminL10n.cs
using System;
using System.Globalization;
using Brasa.Domain.Enums;
using Microsoft.AspNetCore.Http;

namespace Brasa.Areas.Admin.Services;

/// <summary>
/// Centralized Azerbaijani (default) and English localization helpers for the BRASA Admin back-office.
/// </summary>
public static class AdminL10n
{
    /// <summary>Cookie storing the selected Admin UI language (<c>"az"</c> or <c>"en"</c>).</summary>
    public const string CookieName = "brasa_admin_lang";

    private static readonly CultureInfo AzCulture = CultureInfo.GetCultureInfo("az-Latn-AZ");
    private static readonly CultureInfo EnCulture = CultureInfo.GetCultureInfo("en-US");

    /// <summary>
    /// Resolves the active Admin UI language from query/cookie, defaulting to <c>"az"</c>.
    /// </summary>
    public static string ResolveLang(HttpContext? http)
    {
        if (http is null)
        {
            return "az";
        }

        string? queryLang = http.Request.Query["adminLang"].ToString();
        if (string.Equals(queryLang, "en", StringComparison.OrdinalIgnoreCase))
        {
            return "en";
        }

        if (string.Equals(queryLang, "az", StringComparison.OrdinalIgnoreCase))
        {
            return "az";
        }

        if (http.Request.Cookies.TryGetValue(CookieName, out string? cookieLang))
        {
            if (string.Equals(cookieLang, "en", StringComparison.OrdinalIgnoreCase))
            {
                return "en";
            }

            if (string.Equals(cookieLang, "az", StringComparison.OrdinalIgnoreCase))
            {
                return "az";
            }
        }

        return "az";
    }

    /// <summary>Returns <see langword="true"/> when the active Admin UI language is Azerbaijani.</summary>
    public static bool IsAz(HttpContext? http) => ResolveLang(http) == "az";

    /// <summary>Picks the Azerbaijani or English text for the active Admin language.</summary>
    public static string Pick(bool isAz, string az, string en) => isAz ? az : en;

    /// <summary>Formats a <see cref="DateOnly"/> value using the active Admin culture.</summary>
    public static string FormatDate(DateOnly date, string formatAz, string formatEn, bool isAz)
    {
        CultureInfo culture = isAz ? AzCulture : EnCulture;
        return date.ToString(isAz ? formatAz : formatEn, culture);
    }

    /// <summary>Formats a <see cref="DateTime"/> value using the active Admin culture.</summary>
    public static string FormatDateTime(DateTime dt, string formatAz, string formatEn, bool isAz)
    {
        CultureInfo culture = isAz ? AzCulture : EnCulture;
        return dt.ToString(isAz ? formatAz : formatEn, culture);
    }

    /// <summary>Translates an Identity role name.</summary>
    public static string Role(string role, bool isAz) => role switch
    {
        UserRoleNames.SuperAdmin => isAz ? "Baş Admin" : "SuperAdmin",
        UserRoleNames.Admin => isAz ? "Admin" : "Admin",
        _ => role
    };

    /// <summary>Translates a dining area enum value.</summary>
    public static string T(DiningArea area, bool isAz) => area switch
    {
        DiningArea.MainHall => isAz ? "Əsas zal" : "Main Hall",
        DiningArea.Counter => isAz ? "Ocaq tezgahı" : "Fire Counter",
        DiningArea.Terrace => isAz ? "Terras" : "Terrace",
        _ => area.ToString()
    };

    /// <summary>Translates a reservation status enum value.</summary>
    public static string T(ReservationStatus status, bool isAz) => status switch
    {
        ReservationStatus.Confirmed => isAz ? "Təsdiqlənib" : "Confirmed",
        ReservationStatus.Seated => isAz ? "Masada" : "Seated",
        ReservationStatus.Completed => isAz ? "Tamamlanıb" : "Completed",
        ReservationStatus.Cancelled => isAz ? "Ləğv edilib" : "Cancelled",
        ReservationStatus.NoShow => isAz ? "Gəlməyib" : "No Show",
        _ => status.ToString()
    };

    /// <summary>Translates an order status enum value.</summary>
    public static string T(OrderStatus status, bool isAz) => status switch
    {
        OrderStatus.Received => isAz ? "Qəbul edilib" : "Received",
        OrderStatus.OnTheFire => isAz ? "Ocaqda" : "On the Fire",
        OrderStatus.Packed => isAz ? "Paketlənib" : "Packed",
        OrderStatus.ReadyForPickup => isAz ? "Götürməyə hazır" : "Ready for Pickup",
        OrderStatus.OnTheWay => isAz ? "Yoldadır" : "On the Way",
        OrderStatus.Delivered => isAz ? "Çatdırılıb" : "Delivered",
        OrderStatus.Cancelled => isAz ? "Ləğv edilib" : "Cancelled",
        _ => status.ToString()
    };

    /// <summary>Translates an order type enum value.</summary>
    public static string T(OrderType orderType, bool isAz) => orderType switch
    {
        OrderType.Delivery => isAz ? "Çatdırılma" : "Delivery",
        OrderType.Pickup => isAz ? "Özün götür" : "Pickup",
        _ => orderType.ToString()
    };

    /// <summary>Translates a review moderation status enum value.</summary>
    public static string T(ReviewStatus status, bool isAz) => status switch
    {
        ReviewStatus.Pending => isAz ? "Gözləmədə" : "Pending",
        ReviewStatus.Approved => isAz ? "Təsdiqlənib" : "Approved",
        ReviewStatus.Rejected => isAz ? "Rədd edilib" : "Rejected",
        _ => status.ToString()
    };

    /// <summary>Translates a gift card status enum value.</summary>
    public static string T(GiftCardStatus status, bool isAz) => status switch
    {
        GiftCardStatus.Active => isAz ? "Aktiv" : "Active",
        GiftCardStatus.Redeemed => isAz ? "İstifadə edilib" : "Redeemed",
        GiftCardStatus.Expired => isAz ? "Müddəti bitib" : "Expired",
        _ => status.ToString()
    };

    /// <summary>Translates a language enum value.</summary>
    public static string T(Language language, bool isAz) => language switch
    {
        Language.Az => isAz ? "Azərbaycanca (AZ)" : "Azerbaijani (AZ)",
        Language.En => isAz ? "İngiliscə (EN)" : "English (EN)",
        _ => language.ToString()
    };

    /// <summary>Translates an option applicability hint enum value.</summary>
    public static string T(OptionApplicability applicability, bool isAz) => applicability switch
    {
        OptionApplicability.Meat => isAz ? "Ət" : "Meat",
        OptionApplicability.Side => isAz ? "Qarnir" : "Side",
        OptionApplicability.Pizza => isAz ? "Pizza" : "Pizza",
        OptionApplicability.All => isAz ? "Hamısı" : "All",
        _ => applicability.ToString()
    };

    /// <summary>Translates an option type enum value.</summary>
    public static string T(OptionType optionType, bool isAz) => optionType switch
    {
        OptionType.Doneness => isAz ? "Bişmə dərəcəsi" : "Doneness",
        OptionType.Side => isAz ? "Qarnir" : "Side",
        OptionType.AddOn => isAz ? "Əlavə" : "Add-on",
        _ => optionType.ToString()
    };

    /// <summary>Translates review bulk action labels.</summary>
    public static string BulkActionLabel(string? bulkAction, bool isAz) => bulkAction switch
    {
        "Approve" => isAz ? "Təsdiqlə" : "Approve",
        "Reject" => isAz ? "Rədd et" : "Reject",
        "Delete" => isAz ? "Sil" : "Delete",
        _ => bulkAction ?? string.Empty
    };
}
