// File: Domain/Entities/LocalizedText.cs
using Brasa.Domain.Enums;

namespace Brasa.Domain.Entities;

/// <summary>
/// Shared helper for selecting localized EN/AZ text values without duplicating branching logic.
/// </summary>
public static class LocalizedText
{
    /// <summary>
    /// Picks the required English or Azerbaijani text for the given language.
    /// </summary>
    public static string Pick(string english, string azerbaijani, Language language) =>
        language == Language.Az ? azerbaijani : english;

    /// <summary>
    /// Picks an optional English or Azerbaijani text, falling back to the alternate language if null or blank.
    /// </summary>
    public static string? PickOptional(string? english, string? azerbaijani, Language language) =>
        language == Language.Az
            ? (!string.IsNullOrWhiteSpace(azerbaijani) ? azerbaijani : english)
            : (!string.IsNullOrWhiteSpace(english) ? english : azerbaijani);
}
