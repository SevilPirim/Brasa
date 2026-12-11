// File: Services/Implementations/PricingService.cs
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
/// Shared dual-currency server-side pricing engine for cart display, quote calculation, and checkout.
/// </summary>
public sealed class PricingService : IPricingService
{
    private const string GiftCardImageUrl = "https://images.unsplash.com/photo-1556742049-0cfed4f6a45d?w=900&q=80&auto=format&fit=crop";

    private readonly BrasaDbContext _db;

    /// <summary>
    /// Initializes a new <see cref="PricingService"/>.
    /// </summary>
    public PricingService(BrasaDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<Result<PricedOrderComputation>> ComputeAsync(
        OrderType orderType,
        int tipPercent,
        IReadOnlyList<PricingLineInput> requestedLines,
        BrasaOperationalSettings settings,
        Language language,
        bool requireExplicitRequiredOptions = false,
        bool allowUnavailableWarnings = false,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(requestedLines);
        ArgumentNullException.ThrowIfNull(settings);

        if (!settings.TipOptions.Contains(tipPercent))
        {
            string allowed = string.Join(", ", settings.TipOptions);
            return Result<PricedOrderComputation>.ValidationFailure(
                nameof(tipPercent),
                LocalizedText.Pick(
                    $"Tip percentage must be one of: {allowed}%.",
                    $"Bəxşiş faizi bunlardan biri olmalıdır: {allowed}%.",
                    language));
        }

        int[] menuItemIds = requestedLines
            .Where(l => !l.IsGiftCard && l.MenuItemId.HasValue)
            .Select(l => l.MenuItemId!.Value)
            .Distinct()
            .ToArray();

        Dictionary<int, MenuItem> itemsById = menuItemIds.Length == 0
            ? new Dictionary<int, MenuItem>()
            : await _db.MenuItems
                .AsNoTracking()
                .Include(m => m.OptionLinks)
                    .ThenInclude(l => l.MenuItemOption)
                .Where(m => menuItemIds.Contains(m.Id))
                .ToDictionaryAsync(m => m.Id, cancellationToken);

        var pricedLines = new List<PricedLine>(requestedLines.Count);
        var warnings = new List<string>();
        int maxPrepMinutes = requestedLines.Count == 0 ? 0 : 10;

        for (int idx = 0; idx < requestedLines.Count; idx++)
        {
            PricingLineInput line = requestedLines[idx];
            string fieldPrefix = $"Items[{idx}]";

            if (line.IsGiftCard)
            {
                decimal unitUsd = line.CustomGiftCardUsd is > 0m ? line.CustomGiftCardUsd.Value : settings.GiftCardUsd;
                decimal unitAzn = line.CustomGiftCardAzn is > 0m ? line.CustomGiftCardAzn.Value : settings.GiftCardAzn;
                decimal cardTotalUsd = unitUsd * line.Quantity;
                decimal cardTotalAzn = unitAzn * line.Quantity;

                pricedLines.Add(new PricedLine(
                    SourceLineId: line.SourceLineId,
                    MenuItemId: null,
                    IsGiftCard: true,
                    NameEn: "BRASA Digital Gift Card",
                    NameAz: "BRASA Rəqəmsal Hədiyyə Kartı",
                    ImageUrl: GiftCardImageUrl,
                    Quantity: line.Quantity,
                    UnitPriceUsd: unitUsd,
                    UnitPriceAzn: unitAzn,
                    OptionsUnitPriceUsd: 0m,
                    OptionsUnitPriceAzn: 0m,
                    LineTotalUsd: cardTotalUsd,
                    LineTotalAzn: cardTotalAzn,
                    SpecialInstructions: line.SpecialInstructions?.Trim(),
                    RecipientName: line.GiftCardRecipientName?.Trim(),
                    RecipientEmail: line.GiftCardRecipientEmail?.Trim(),
                    SenderName: line.GiftCardSenderName?.Trim(),
                    PersonalMessage: line.GiftCardPersonalMessage?.Trim(),
                    Options: Array.Empty<PricedOption>()));
                continue;
            }

            if (line.MenuItemId is null || !itemsById.TryGetValue(line.MenuItemId.Value, out MenuItem? menuItem))
            {
                if (allowUnavailableWarnings)
                {
                    warnings.Add(LocalizedText.Pick(
                        $"Menu item #{line.MenuItemId} is no longer available and should be removed.",
                        $"#{line.MenuItemId} menyu məhsulu artıq mövcud deyil və səbətdən silinməlidir.",
                        language));
                    continue;
                }

                return Result<PricedOrderComputation>.ValidationFailure(
                    $"{fieldPrefix}.MenuItemId",
                    LocalizedText.Pick(
                        "Requested menu item does not exist or has been removed.",
                        "Seçilmiş menyu məhsulu mövcud deyil və ya silinib.",
                        language));
            }

            if (!menuItem.IsAvailable)
            {
                string unavailableMsg = LocalizedText.Pick(
                    $"{menuItem.NameEn} is currently unavailable.",
                    $"{menuItem.NameAz} hazırda mövcud deyil.",
                    language);

                if (allowUnavailableWarnings)
                {
                    warnings.Add(unavailableMsg);
                }
                else
                {
                    return Result<PricedOrderComputation>.ValidationFailure($"{fieldPrefix}.MenuItemId", unavailableMsg);
                }
            }

            if (menuItem.PrepMinutes > maxPrepMinutes)
            {
                maxPrepMinutes = menuItem.PrepMinutes;
            }

            Dictionary<int, MenuItemOptionLink> allowedLinks = menuItem.OptionLinks
                .Where(l => l.MenuItemOption is { IsAvailable: true })
                .ToDictionary(l => l.MenuItemOptionId);

            var selectedOptions = new List<PricedOption>();
            int[] distinctSelectedIds = (line.SelectedOptionIds ?? Array.Empty<int>()).Distinct().ToArray();

            foreach (int optId in distinctSelectedIds)
            {
                if (!allowedLinks.TryGetValue(optId, out MenuItemOptionLink? link) || link.MenuItemOption is null)
                {
                    string invalidOptMsg = LocalizedText.Pick(
                        $"Option #{optId} is not valid or available for {menuItem.NameEn}.",
                        $"#{optId} seçimi {menuItem.NameAz} üçün uyğun və ya aktiv deyil.",
                        language);

                    if (allowUnavailableWarnings)
                    {
                        warnings.Add(invalidOptMsg);
                        continue;
                    }

                    return Result<PricedOrderComputation>.ValidationFailure(
                        $"{fieldPrefix}.SelectedOptionIds",
                        invalidOptMsg);
                }

                MenuItemOption opt = link.MenuItemOption;
                selectedOptions.Add(new PricedOption(
                    opt.Id,
                    opt.OptionType,
                    opt.NameEn,
                    opt.NameAz,
                    opt.ExtraPriceUsd,
                    opt.ExtraPriceAzn));
            }

            // Only Doneness is mandatory (meat cuts); Side selection remains optional across all dishes.
            foreach (IGrouping<OptionType, MenuItemOptionLink> requiredGroup in allowedLinks.Values
                         .Where(l => l.MenuItemOption!.OptionType == OptionType.Doneness &&
                                     (l.MenuItemOption!.IsRequired ||
                                      menuItem.ApplicableOptionKind == OptionApplicability.Meat))
                         .GroupBy(l => l.MenuItemOption!.OptionType))
            {
                int countInGroup = selectedOptions.Count(o => o.OptionType == requiredGroup.Key);
                if (countInGroup > 1)
                {
                    return Result<PricedOrderComputation>.ValidationFailure(
                        $"{fieldPrefix}.SelectedOptionIds",
                        LocalizedText.Pick(
                            $"Please select only one {requiredGroup.Key} option for {menuItem.NameEn}.",
                            $"{menuItem.NameAz} üçün yalnız bir {requiredGroup.Key} seçimi edin.",
                            language));
                }

                if (countInGroup == 0)
                {
                    if (requireExplicitRequiredOptions)
                    {
                        string missingRequiredMsg = LocalizedText.Pick(
                            $"{requiredGroup.Key} selection is required for {menuItem.NameEn}.",
                            $"{menuItem.NameAz} üçün {requiredGroup.Key} seçimi məcburidir.",
                            language);

                        if (allowUnavailableWarnings)
                        {
                            warnings.Add(missingRequiredMsg);
                        }
                        else
                        {
                            return Result<PricedOrderComputation>.ValidationFailure(
                                $"{fieldPrefix}.SelectedOptionIds",
                                missingRequiredMsg);
                        }
                    }
                    else
                    {
                        MenuItemOptionLink? defaultLink = requiredGroup.FirstOrDefault(l => l.IsDefault)
                            ?? requiredGroup.FirstOrDefault();

                        if (defaultLink?.MenuItemOption is not null)
                        {
                            MenuItemOption opt = defaultLink.MenuItemOption;
                            selectedOptions.Add(new PricedOption(
                                opt.Id,
                                opt.OptionType,
                                opt.NameEn,
                                opt.NameAz,
                                opt.ExtraPriceUsd,
                                opt.ExtraPriceAzn));
                        }
                    }
                }
            }

            // Ensure single selection even on optional groups (Side).
            foreach (OptionType singleGroup in new[] { OptionType.Doneness, OptionType.Side })
            {
                if (selectedOptions.Count(o => o.OptionType == singleGroup) > 1)
                {
                    return Result<PricedOrderComputation>.ValidationFailure(
                        $"{fieldPrefix}.SelectedOptionIds",
                        LocalizedText.Pick(
                            $"Please select at most one {singleGroup} option for {menuItem.NameEn}.",
                            $"{menuItem.NameAz} üçün ən çoxu bir {singleGroup} seçimi edə bilərsiniz.",
                            language));
                }
            }

            decimal optUsd = selectedOptions.Sum(o => o.ExtraPriceUsd);
            decimal optAzn = selectedOptions.Sum(o => o.ExtraPriceAzn);
            decimal unitTotalUsd = menuItem.PriceUsd + optUsd;
            decimal unitTotalAzn = menuItem.PriceAzn + optAzn;

            pricedLines.Add(new PricedLine(
                SourceLineId: line.SourceLineId,
                MenuItemId: menuItem.Id,
                IsGiftCard: false,
                NameEn: menuItem.NameEn,
                NameAz: menuItem.NameAz,
                ImageUrl: menuItem.ImageUrl,
                Quantity: line.Quantity,
                UnitPriceUsd: menuItem.PriceUsd,
                UnitPriceAzn: menuItem.PriceAzn,
                OptionsUnitPriceUsd: optUsd,
                OptionsUnitPriceAzn: optAzn,
                LineTotalUsd: unitTotalUsd * line.Quantity,
                LineTotalAzn: unitTotalAzn * line.Quantity,
                SpecialInstructions: string.IsNullOrWhiteSpace(line.SpecialInstructions) ? null : line.SpecialInstructions.Trim(),
                RecipientName: null,
                RecipientEmail: null,
                SenderName: null,
                PersonalMessage: null,
                Options: selectedOptions));
        }

        decimal subtotalUsd = pricedLines.Sum(l => l.LineTotalUsd);
        decimal subtotalAzn = pricedLines.Sum(l => l.LineTotalAzn);

        bool hasFoodOrEmpty = pricedLines.Count == 0 || pricedLines.Any(l => !l.IsGiftCard);
        bool meetsMin = orderType == OrderType.Pickup ||
            (pricedLines.Count > 0 &&
             (language == Language.Az ? subtotalAzn >= settings.DeliveryMinAzn : subtotalUsd >= settings.DeliveryMinUsd));

        bool qualifiesFreeDelivery = orderType == OrderType.Delivery &&
            pricedLines.Count > 0 &&
            (language == Language.Az ? subtotalAzn >= settings.FreeDeliveryAzn : subtotalUsd >= settings.FreeDeliveryUsd);

        decimal deliveryFeeUsd = pricedLines.Count > 0 &&
            orderType == OrderType.Delivery &&
            hasFoodOrEmpty &&
            subtotalUsd < settings.FreeDeliveryUsd
            ? settings.DeliveryFeeUsd
            : 0m;

        decimal deliveryFeeAzn = pricedLines.Count > 0 &&
            orderType == OrderType.Delivery &&
            hasFoodOrEmpty &&
            subtotalAzn < settings.FreeDeliveryAzn
            ? settings.DeliveryFeeAzn
            : 0m;

        decimal tipUsd = Math.Round(subtotalUsd * tipPercent / 100m, 2, MidpointRounding.AwayFromZero);
        decimal tipAzn = Math.Round(subtotalAzn * tipPercent / 100m, 2, MidpointRounding.AwayFromZero);

        decimal totalUsd = subtotalUsd + deliveryFeeUsd + tipUsd;
        decimal totalAzn = subtotalAzn + deliveryFeeAzn + tipAzn;

        decimal deliveryMin = Money.Pick(settings.DeliveryMinUsd, settings.DeliveryMinAzn, language);
        decimal freeThreshold = Money.Pick(settings.FreeDeliveryUsd, settings.FreeDeliveryAzn, language);
        decimal activeSubtotal = Money.Pick(subtotalUsd, subtotalAzn, language);
        decimal remainingForFree = orderType == OrderType.Delivery
            ? Math.Max(0m, freeThreshold - activeSubtotal)
            : 0m;

        int progressPercent = orderType == OrderType.Pickup || freeThreshold <= 0m
            ? 100
            : (int)Math.Clamp(Math.Round(activeSubtotal / freeThreshold * 100m, MidpointRounding.AwayFromZero), 0m, 100m);

        int estimatedMinutes = pricedLines.Count == 0
            ? 0
            : orderType == OrderType.Delivery
                ? maxPrepMinutes + settings.DeliveryEtaMinutes
                : maxPrepMinutes + 5;

        List<OrderLineDto> quoteLines = pricedLines
            .Select(l => new OrderLineDto(
                l.SourceLineId ?? 0,
                l.MenuItemId,
                l.IsGiftCard,
                LocalizedText.Pick(l.NameEn, l.NameAz, language),
                l.NameEn,
                l.NameAz,
                l.Quantity,
                Money.Pick(l.UnitPriceUsd, l.UnitPriceAzn, language),
                Money.Format(l.UnitPriceUsd, l.UnitPriceAzn, language),
                Money.Pick(l.OptionsUnitPriceUsd, l.OptionsUnitPriceAzn, language),
                Money.Pick(l.LineTotalUsd, l.LineTotalAzn, language),
                Money.Format(l.LineTotalUsd, l.LineTotalAzn, language),
                l.SpecialInstructions,
                l.Options.Select(o => new OrderLineOptionDto(
                    o.OptionId,
                    o.OptionType,
                    LocalizedText.Pick(o.NameEn, o.NameAz, language),
                    Money.Pick(o.ExtraPriceUsd, o.ExtraPriceAzn, language),
                    Money.Format(o.ExtraPriceUsd, o.ExtraPriceAzn, language))).ToList()))
            .ToList();

        var quote = new OrderQuoteResponseDto(
            language,
            orderType,
            meetsMin,
            deliveryMin,
            Money.Format(deliveryMin, language),
            qualifiesFreeDelivery,
            freeThreshold,
            Money.Format(freeThreshold, language),
            remainingForFree,
            Money.Format(remainingForFree, language),
            progressPercent,
            tipPercent,
            activeSubtotal,
            Money.Format(activeSubtotal, language),
            Money.Pick(deliveryFeeUsd, deliveryFeeAzn, language),
            Money.Format(deliveryFeeUsd, deliveryFeeAzn, language),
            Money.Pick(tipUsd, tipAzn, language),
            Money.Format(tipUsd, tipAzn, language),
            Money.Pick(totalUsd, totalAzn, language),
            Money.Format(totalUsd, totalAzn, language),
            subtotalUsd,
            subtotalAzn,
            deliveryFeeUsd,
            deliveryFeeAzn,
            tipUsd,
            tipAzn,
            totalUsd,
            totalAzn,
            estimatedMinutes,
            quoteLines);

        return Result<PricedOrderComputation>.Success(new PricedOrderComputation(quote, pricedLines, warnings));
    }
}
