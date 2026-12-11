// File: Services/Interfaces/ILocalizationService.cs
using Brasa.Domain.Enums;

namespace Brasa.Services.Interfaces;

/// <summary>
/// Resolves and persists the active UI language (<see cref="Language.En"/> or <see cref="Language.Az"/>).
/// </summary>
public interface ILocalizationService
{
    /// <summary>
    /// Resolves language from query string (<c>?lang=</c>), cookie, and <c>Accept-Language</c> header, defaulting to <see cref="Language.En"/>.
    /// </summary>
    Language GetCurrentLanguage();

    /// <summary>
    /// Parses a language string code (e.g. "en", "az", "az-AZ") with a fallback.
    /// </summary>
    Language ParseLanguage(string? value, Language fallback = Language.En);

    /// <summary>
    /// Converts a <see cref="Language"/> enum value to its lowercase ISO code ("en" or "az").
    /// </summary>
    string ToCode(Language language);

    /// <summary>
    /// Persists the preferred language cookie on the current HTTP response when available.
    /// </summary>
    void SetLanguageCookie(Language language);

    /// <summary>
    /// Picks the localized English or Azerbaijani text for the active or specified language.
    /// </summary>
    string Pick(string english, string azerbaijani, Language? overrideLanguage = null);
}
