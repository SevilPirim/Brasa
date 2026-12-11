// File: Services/Implementations/GiftCardService.cs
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
/// Implements gift card denomination discovery and balance lookup.
/// </summary>
public sealed class GiftCardService : IGiftCardService
{
    private readonly BrasaDbContext _db;
    private readonly AppSettingsReader _settingsReader;

    /// <summary>
    /// Initializes a new <see cref="GiftCardService"/>.
    /// </summary>
    public GiftCardService(BrasaDbContext db, AppSettingsReader settingsReader)
    {
        _db = db;
        _settingsReader = settingsReader;
    }

    /// <inheritdoc />
    public async Task<Result<GiftCardConfigDto>> GetConfigAsync(
        Language language,
        CancellationToken cancellationToken = default)
    {
        BrasaOperationalSettings settings = await _settingsReader.GetAsync(cancellationToken);
        decimal amount = Money.Pick(settings.GiftCardUsd, settings.GiftCardAzn, language);

        string title = LocalizedText.Pick(
            "BRASA Digital Gift Card",
            "BRASA Rəqəmsal Hədiyyə Kartı",
            language);

        string description = LocalizedText.Pick(
            "Redeemable for open-fire dining, chef's counter tasting experiences, and hearth dishes.",
            "Açıq ocaq təamları, aşpaz tezgahı dadım menyusu və şam yeməkləri üçün keçərlidir.",
            language);

        return Result<GiftCardConfigDto>.Success(new GiftCardConfigDto(
            language,
            amount,
            Money.Format(amount, language),
            settings.GiftCardUsd,
            settings.GiftCardAzn,
            title,
            description));
    }

    /// <inheritdoc />
    public async Task<Result<GiftCardLookupDto>> LookupByCodeAsync(
        string code,
        Language language,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return Result<GiftCardLookupDto>.NotFound(
                LocalizedText.Pick("Gift card was not found.", "Hədiyyə kartı tapılmadı.", language),
                "GIFT_CARD_NOT_FOUND");
        }

        string normalized = code.Trim().ToUpperInvariant();
        GiftCard? card = await _db.GiftCards
            .AsNoTracking()
            .FirstOrDefaultAsync(g => g.Code == normalized, cancellationToken);

        if (card is null)
        {
            return Result<GiftCardLookupDto>.NotFound(
                LocalizedText.Pick("Gift card was not found.", "Hədiyyə kartı tapılmadı.", language),
                "GIFT_CARD_NOT_FOUND");
        }

        return Result<GiftCardLookupDto>.Success(new GiftCardLookupDto(
            card.Code,
            card.GetInitialAmount(language),
            card.GetFormattedInitialAmount(language),
            card.GetRemainingBalance(language),
            card.GetFormattedRemainingBalance(language),
            card.Status,
            card.RecipientName,
            card.ExpiresAtUtc));
    }
}
