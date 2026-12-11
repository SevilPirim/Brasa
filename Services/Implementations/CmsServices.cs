// File: Services/Implementations/CmsServices.cs
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Data;
using Brasa.Domain.Entities;
using Brasa.Domain.Enums;
using Brasa.Services.Common;
using Brasa.Services.DTOs;
using Brasa.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Brasa.Services.Implementations;

/// <summary>
/// Serves localized About CMS copy, chef highlight, and metric cards.
/// </summary>
public sealed class AboutService : IAboutService
{
    private readonly BrasaDbContext _db;

    /// <summary>
    /// Initializes a new <see cref="AboutService"/>.
    /// </summary>
    public AboutService(BrasaDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<Result<AboutSectionDto>> GetAboutAsync(
        Language language,
        CancellationToken cancellationToken = default)
    {
        AboutSection? section = await _db.AboutSections
            .AsNoTracking()
            .Include(a => a.Stats.OrderBy(s => s.SortOrder))
            .OrderBy(a => a.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (section is null)
        {
            return Result<AboutSectionDto>.NotFound(
                LocalizedText.Pick("About content is not configured.", "Haqqımızda bölməsi tapılmadı.", language),
                "ABOUT_NOT_FOUND");
        }

        List<AboutStatDto> stats = section.Stats
            .OrderBy(s => s.SortOrder)
            .Select(s => new AboutStatDto(
                s.Id,
                s.Value,
                s.GetLabel(language),
                s.GetUnit(language),
                s.SortOrder))
            .ToList();

        return Result<AboutSectionDto>.Success(new AboutSectionDto(
            section.GetTitle(language),
            section.GetSubtitle(language),
            section.GetStoryParagraph1(language),
            section.GetStoryParagraph2(language),
            section.GetStoryParagraph3(language),
            section.GetPhilosophy(language),
            section.ChefName,
            section.GetChefRole(language),
            section.GetChefQuote(language),
            section.PrimaryImageUrl,
            section.SecondaryImageUrl,
            section.ChefImageUrl,
            stats));
    }
}

/// <summary>
/// Serves venue info and computes live open/kitchen status from the system clock.
/// </summary>
public sealed class RestaurantInfoService : IRestaurantInfoService
{
    private readonly BrasaDbContext _db;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new <see cref="RestaurantInfoService"/>.
    /// </summary>
    public RestaurantInfoService(BrasaDbContext db, TimeProvider timeProvider)
    {
        _db = db;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task<Result<RestaurantInfoDto>> GetInfoAsync(
        Language language,
        CancellationToken cancellationToken = default)
    {
        RestaurantInfo? info = await _db.RestaurantInfos
            .AsNoTracking()
            .OrderBy(r => r.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (info is null)
        {
            return Result<RestaurantInfoDto>.NotFound(
                LocalizedText.Pick("Restaurant information is not configured.", "Restoran məlumatları tapılmadı.", language),
                "INFO_NOT_FOUND");
        }

        DateTimeOffset nowLocal = _timeProvider.GetLocalNow();
        TimeSpan currentTime = nowLocal.TimeOfDay;

        bool isOpenNow = IsTimeWithinSchedule(currentTime, info.OpeningTime, info.ClosingTime);
        bool isKitchenOpenNow = IsTimeWithinSchedule(currentTime, info.OpeningTime, info.KitchenClosingTime);

        string statusLabel = (isOpenNow, isKitchenOpenNow) switch
        {
            (true, true) => LocalizedText.Pick("Open now", "İndi açıqdır", language),
            (true, false) => LocalizedText.Pick("Bar open · Kitchen closed", "Bar açıqdır · Mətbəx bağlıdır", language),
            _ => LocalizedText.Pick("Closed now", "Hazırda bağlıdır", language)
        };

        return Result<RestaurantInfoDto>.Success(new RestaurantInfoDto(
            info.BrandName,
            info.GetAddress(language),
            info.Phone,
            info.Email,
            info.GetWorkingHours(language),
            info.OpeningTime,
            info.KitchenClosingTime,
            info.ClosingTime,
            info.Latitude,
            info.Longitude,
            info.MapZoom,
            info.InstagramUrl,
            info.GetTagline(language),
            isOpenNow,
            isKitchenOpenNow,
            statusLabel,
            nowLocal));
    }

    private static bool IsTimeWithinSchedule(TimeSpan current, TimeSpan open, TimeSpan close)
    {
        if (close >= open)
        {
            return current >= open && current <= close;
        }

        // Handle schedules that cross midnight (e.g., 12:00 - 02:00).
        return current >= open || current <= close;
    }
}
