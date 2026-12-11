// File: Services/Search/TextNormalizer.cs
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Brasa.Services.Search;

/// <summary>
/// Case-insensitive, diacritic-insensitive text normalizer tailored for Azerbaijani and English characters
/// (<c>ə/e, ı/i, İ/i, ö/o, ü/u, ç/c, ş/s, ğ/g</c>) and token-based search indexing.
/// </summary>
public static class TextNormalizer
{
    /// <summary>
    /// Normalizes input text into a lowercase ASCII string with Azerbaijani letters mapped cleanly,
    /// combining diacritics removed, and punctuation collapsed into single spaces.
    /// </summary>
    public static string Normalize(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return string.Empty;
        }

        string decomposed = input.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);
        bool pendingSpace = false;

        foreach (char ch in decomposed)
        {
            UnicodeCategory category = CharUnicodeInfo.GetUnicodeCategory(ch);
            if (category == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            char mapped = MapCharacter(ch);
            if (IsAsciiLetterOrDigit(mapped))
            {
                if (pendingSpace && sb.Length > 0)
                {
                    sb.Append(' ');
                }

                sb.Append(mapped);
                pendingSpace = false;
            }
            else if (sb.Length > 0)
            {
                pendingSpace = true;
            }
        }

        return sb.ToString();
    }

    /// <summary>
    /// Normalizes text and splits it into lowercase alphanumeric tokens.
    /// </summary>
    public static IReadOnlyList<string> Tokenize(string? input)
    {
        string normalized = Normalize(input);
        if (normalized.Length == 0)
        {
            return Array.Empty<string>();
        }

        return normalized.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    }

    /// <summary>
    /// Normalizes text and returns distinct lowercase alphanumeric tokens preserving first-seen order.
    /// </summary>
    public static IReadOnlyList<string> TokenizeDistinct(string? input)
    {
        IReadOnlyList<string> tokens = Tokenize(input);
        if (tokens.Count <= 1)
        {
            return tokens;
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        var distinct = new List<string>(tokens.Count);
        foreach (string token in tokens)
        {
            if (seen.Add(token))
            {
                distinct.Add(token);
            }
        }

        return distinct;
    }

    private static char MapCharacter(char ch) =>
        ch switch
        {
            'ə' or 'Ə' or 'e' or 'E' => 'e',
            'ı' or 'I' or 'İ' or 'i' => 'i',
            'ö' or 'Ö' or 'o' or 'O' => 'o',
            'ü' or 'Ü' or 'u' or 'U' => 'u',
            'ç' or 'Ç' or 'c' or 'C' => 'c',
            'ş' or 'Ş' or 's' or 'S' => 's',
            'ğ' or 'Ğ' or 'g' or 'G' => 'g',
            'ß' => 's',
            'ø' or 'Ø' => 'o',
            'ł' or 'Ł' => 'l',
            _ when ch is >= 'A' and <= 'Z' => (char)(ch + ('a' - 'A')),
            _ => char.ToLowerInvariant(ch)
        };

    private static bool IsAsciiLetterOrDigit(char ch) =>
        (ch is >= 'a' and <= 'z') || (ch is >= '0' and <= '9');
}
