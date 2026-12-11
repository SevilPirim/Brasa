// File: Services/Implementations/LocalizationService.cs
using System;
using System.Collections.Generic;
using System.Linq;
using Brasa.Domain.Entities;
using Brasa.Domain.Enums;
using Brasa.Services.Interfaces;
using Microsoft.AspNetCore.Http;

namespace Brasa.Services.Implementations;

/// <summary>
/// Resolves active UI language from query string, cookie, or <c>Accept-Language</c> header.
/// </summary>
public sealed class LocalizationService : ILocalizationService
{
    /// <summary>Cookie key storing the guest's language preference.</summary>
    public const string LanguageCookieName = "brasa_lang";

    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new <see cref="LocalizationService"/>.
    /// </summary>
    public LocalizationService(IHttpContextAccessor httpContextAccessor, TimeProvider timeProvider)
    {
        _httpContextAccessor = httpContextAccessor;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public Language GetCurrentLanguage()
    {
        HttpContext? context = _httpContextAccessor.HttpContext;
        if (context is null)
        {
            return Language.En;
        }

        if (context.Request.Query.TryGetValue("lang", out var queryValues))
        {
            string? rawQuery = queryValues.FirstOrDefault();
            if (TryParseLanguage(rawQuery, out Language queryLang))
            {
                return queryLang;
            }
        }

        if (context.Request.Cookies.TryGetValue(LanguageCookieName, out string? cookieValue) &&
            TryParseLanguage(cookieValue, out Language cookieLang))
        {
            return cookieLang;
        }

        string acceptLanguage = context.Request.Headers.AcceptLanguage.ToString();
        if (!string.IsNullOrWhiteSpace(acceptLanguage))
        {
            foreach (string token in ParseAcceptLanguageOrder(acceptLanguage))
            {
                if (TryParseLanguage(token, out Language headerLang))
                {
                    return headerLang;
                }
            }
        }

        return Language.En;
    }

    /// <inheritdoc />
    public Language ParseLanguage(string? value, Language fallback = Language.En) =>
        TryParseLanguage(value, out Language parsed) ? parsed : fallback;

    /// <inheritdoc />
    public string ToCode(Language language) => language == Language.Az ? "az" : "en";

    /// <inheritdoc />
    public void SetLanguageCookie(Language language)
    {
        HttpContext? context = _httpContextAccessor.HttpContext;
        if (context is null)
        {
            return;
        }

        context.Response.Cookies.Append(
            LanguageCookieName,
            ToCode(language),
            new CookieOptions
            {
                HttpOnly = false,
                IsEssential = true,
                SameSite = SameSiteMode.Lax,
                Expires = _timeProvider.GetUtcNow().AddYears(1)
            });
    }

    /// <inheritdoc />
    public string Pick(string english, string azerbaijani, Language? overrideLanguage = null) =>
        LocalizedText.Pick(english, azerbaijani, overrideLanguage ?? GetCurrentLanguage());

    private static bool TryParseLanguage(string? value, out Language language)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            language = Language.En;
            return false;
        }

        string normalized = value.Trim().ToLowerInvariant();
        if (normalized == "az" || normalized.StartsWith("az-", StringComparison.Ordinal))
        {
            language = Language.Az;
            return true;
        }

        if (normalized == "en" || normalized.StartsWith("en-", StringComparison.Ordinal))
        {
            language = Language.En;
            return true;
        }

        language = Language.En;
        return false;
    }

    private static IEnumerable<string> ParseAcceptLanguageOrder(string header)
    {
        return header
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(part =>
            {
                string[] segments = part.Split(';', StringSplitOptions.TrimEntries);
                string langTag = segments[0];
                double quality = 1.0;

                for (int i = 1; i < segments.Length; i++)
                {
                    if (segments[i].StartsWith("q=", StringComparison.OrdinalIgnoreCase) &&
                        double.TryParse(
                            segments[i].AsSpan(2),
                            System.Globalization.NumberStyles.Float,
                            System.Globalization.CultureInfo.InvariantCulture,
                            out double parsedQ))
                    {
                        quality = parsedQ;
                    }
                }

                return (Tag: langTag, Quality: quality);
            })
            .OrderByDescending(x => x.Quality)
            .Select(x => x.Tag);
    }
}
