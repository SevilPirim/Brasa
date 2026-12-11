// File: Tests/Brasa.Tests/AdminL10nTests.cs
using System;
using Brasa.Areas.Admin.Services;
using Brasa.Domain.Enums;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace Brasa.Tests;

public sealed class AdminL10nTests
{
    [Fact]
    public void ResolveLang_DefaultsToAzerbaijani_AndRespectsCookieAndQuery()
    {
        DefaultHttpContext defaultCtx = new();
        Assert.Equal("az", AdminL10n.ResolveLang(defaultCtx));
        Assert.True(AdminL10n.IsAz(defaultCtx));

        DefaultHttpContext cookieEn = new();
        cookieEn.Request.Headers.Cookie = $"{AdminL10n.CookieName}=en";
        Assert.Equal("en", AdminL10n.ResolveLang(cookieEn));
        Assert.False(AdminL10n.IsAz(cookieEn));

        DefaultHttpContext queryAz = new();
        queryAz.Request.Headers.Cookie = $"{AdminL10n.CookieName}=en";
        queryAz.Request.QueryString = new QueryString("?adminLang=az");
        Assert.Equal("az", AdminL10n.ResolveLang(queryAz));
    }

    [Fact]
    public void EnumTranslations_ReturnNaturalAzerbaijaniLabels()
    {
        Assert.Equal("Baş Admin", AdminL10n.Role(UserRoleNames.SuperAdmin, true));
        Assert.Equal("Əsas zal", AdminL10n.T(DiningArea.MainHall, true));
        Assert.Equal("Təsdiqlənib", AdminL10n.T(ReservationStatus.Confirmed, true));
        Assert.Equal("Ocaqda", AdminL10n.T(OrderStatus.OnTheFire, true));
        Assert.Equal("Çatdırılma", AdminL10n.T(OrderType.Delivery, true));
        Assert.Equal("Gözləmədə", AdminL10n.T(ReviewStatus.Pending, true));
        Assert.Equal("Aktiv", AdminL10n.T(GiftCardStatus.Active, true));
    }

    [Fact]
    public void FormatDate_UsesAzLatnMonthNames_WhenAzerbaijaniIsActive()
    {
        string formatted = AdminL10n.FormatDate(new DateOnly(2026, 12, 10), "dd MMM", "MMM dd", isAz: true);
        Assert.Equal("10 dek", formatted);
    }
}
