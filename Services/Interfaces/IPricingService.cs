// File: Services/Interfaces/IPricingService.cs
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Domain.Enums;
using Brasa.Services.Common;
using Brasa.Services.DTOs;

namespace Brasa.Services.Interfaces;

/// <summary>
/// Normalized item input passed to <see cref="IPricingService"/> by both direct order endpoints and persistent carts.
/// </summary>
public sealed record PricingLineInput(
    int? SourceLineId,
    int? MenuItemId,
    bool IsGiftCard,
    decimal? CustomGiftCardUsd,
    decimal? CustomGiftCardAzn,
    int Quantity,
    IReadOnlyList<int> SelectedOptionIds,
    string? SpecialInstructions,
    string? GiftCardRecipientName,
    string? GiftCardRecipientEmail,
    string? GiftCardSenderName,
    string? GiftCardPersonalMessage);

/// <summary>
/// Server-resolved option snapshot and dual-currency extra charge.
/// </summary>
public sealed record PricedOption(
    int OptionId,
    OptionType OptionType,
    string NameEn,
    string NameAz,
    decimal ExtraPriceUsd,
    decimal ExtraPriceAzn);

/// <summary>
/// Server-resolved order or cart line snapshot with localized names, image URL, and dual-currency totals.
/// </summary>
public sealed record PricedLine(
    int? SourceLineId,
    int? MenuItemId,
    bool IsGiftCard,
    string NameEn,
    string NameAz,
    string? ImageUrl,
    int Quantity,
    decimal UnitPriceUsd,
    decimal UnitPriceAzn,
    decimal OptionsUnitPriceUsd,
    decimal OptionsUnitPriceAzn,
    decimal LineTotalUsd,
    decimal LineTotalAzn,
    string? SpecialInstructions,
    string? RecipientName,
    string? RecipientEmail,
    string? SenderName,
    string? PersonalMessage,
    IReadOnlyList<PricedOption> Options);

/// <summary>
/// Authoritative server-side dual-currency pricing computation shared by <c>OrderService</c> and <c>CartService</c>.
/// </summary>
public sealed record PricedOrderComputation(
    OrderQuoteResponseDto Quote,
    IReadOnlyList<PricedLine> Lines,
    IReadOnlyList<string> Warnings);

/// <summary>
/// Calculates server-authoritative order and cart pricing, option validation, delivery rules, tip, and totals in USD and AZN.
/// </summary>
public interface IPricingService
{
    /// <summary>
    /// Validates and calculates dual-currency line snapshots, delivery fees, free-delivery progress, tip, and totals.
    /// </summary>
    Task<Result<PricedOrderComputation>> ComputeAsync(
        OrderType orderType,
        int tipPercent,
        IReadOnlyList<PricingLineInput> requestedLines,
        BrasaOperationalSettings settings,
        Language language,
        bool requireExplicitRequiredOptions = false,
        bool allowUnavailableWarnings = false,
        CancellationToken cancellationToken = default);
}
