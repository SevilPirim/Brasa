// File: Domain/Entities/Money.cs
using System.Globalization;
using Brasa.Domain.Enums;

namespace Brasa.Domain.Entities;

/// <summary>
/// Currency selection and formatting helpers for dual-currency USD/AZN pricing.
/// </summary>
public static class Money
{
    /// <summary>
    /// Selects the monetary amount matching the specified language.
    /// </summary>
    public static decimal Pick(decimal priceUsd, decimal priceAzn, Language language) =>
        language == Language.Az ? priceAzn : priceUsd;

    /// <summary>
    /// Formats a single amount using the currency symbol and placement for the specified language
    /// (for example "$16.00" in EN and "27.00 ₼" in AZ).
    /// </summary>
    public static string Format(decimal amount, Language language)
    {
        string numeric = amount.ToString("F2", CultureInfo.InvariantCulture);
        return language == Language.Az ? $"{numeric} ₼" : $"${numeric}";
    }

    /// <summary>
    /// Selects and formats the matching USD or AZN amount for the specified language.
    /// </summary>
    public static string Format(decimal priceUsd, decimal priceAzn, Language language) =>
        Format(Pick(priceUsd, priceAzn, language), language);
}
