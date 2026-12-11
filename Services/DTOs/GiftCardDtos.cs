// File: Services/DTOs/GiftCardDtos.cs
using System;
using Brasa.Domain.Enums;

namespace Brasa.Services.DTOs;

/// <summary>
/// Public gift card offering configuration (denomination and localized currency formatting).
/// </summary>
public sealed record GiftCardConfigDto(
    Language Language,
    decimal Amount,
    string FormattedAmount,
    decimal AmountUsd,
    decimal AmountAzn,
    string Title,
    string Description);

/// <summary>
/// Public gift card balance and status lookup projection.
/// </summary>
public sealed record GiftCardLookupDto(
    string Code,
    decimal InitialAmount,
    string FormattedInitialAmount,
    decimal RemainingBalance,
    string FormattedRemainingBalance,
    GiftCardStatus Status,
    string? RecipientName,
    DateTime? ExpiresAtUtc);
