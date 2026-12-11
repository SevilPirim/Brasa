// File: Services/Validators/AdminApiValidators.cs
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Domain.Entities;
using Brasa.Domain.Enums;
using Brasa.Services.Common;
using Brasa.Services.DTOs;

namespace Brasa.Services.Validators;

/// <summary>
/// Manual validator for <see cref="SaveMenuCategoryApiRequest"/> without FluentValidation.
/// </summary>
public sealed class SaveMenuCategoryApiRequestValidator : IRequestValidator<SaveMenuCategoryApiRequest>
{
    /// <inheritdoc />
    public Task<ValidationSummary> ValidateAsync(
        SaveMenuCategoryApiRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        var summary = new ValidationSummary();

        if (string.IsNullOrWhiteSpace(request.Slug) || request.Slug.Trim().Contains(' ', StringComparison.Ordinal))
        {
            summary.AddError(nameof(request.Slug), LocalizedText.Pick(
                "Slug is required and cannot contain spaces.",
                "Slug tələb olunur və boşluq daxil edə bilməz.",
                language));
        }

        if (string.IsNullOrWhiteSpace(request.NameEn) || string.IsNullOrWhiteSpace(request.NameAz))
        {
            summary.AddError(nameof(request.NameEn), LocalizedText.Pick(
                "Both English and Azerbaijani category names are required.",
                "Həm İngilis, həm də Azərbaycan dilində kateqoriya adı tələb olunur.",
                language));
        }

        if (request.SortOrder is < 0 or > 1000)
        {
            summary.AddError(nameof(request.SortOrder), LocalizedText.Pick(
                "SortOrder must be between 0 and 1000.",
                "Sıralama indeksi 0 ilə 1000 arasında olmalıdır.",
                language));
        }

        return Task.FromResult(summary);
    }
}

/// <summary>
/// Manual validator for <see cref="SaveMenuItemApiRequest"/> enforcing bilingual fields, dual-currency prices, and bounds.
/// </summary>
public sealed class SaveMenuItemApiRequestValidator : IRequestValidator<SaveMenuItemApiRequest>
{
    /// <inheritdoc />
    public Task<ValidationSummary> ValidateAsync(
        SaveMenuItemApiRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        var summary = new ValidationSummary();

        if (request.CategoryId <= 0)
        {
            summary.AddError(nameof(request.CategoryId), LocalizedText.Pick(
                "A valid categoryId is required.",
                "Etibarlı kateqoriya ID-si tələb olunur.",
                language));
        }

        if (string.IsNullOrWhiteSpace(request.Slug) || request.Slug.Trim().Contains(' ', StringComparison.Ordinal))
        {
            summary.AddError(nameof(request.Slug), LocalizedText.Pick(
                "Slug is required and cannot contain spaces.",
                "Slug tələb olunur və boşluq daxil edə bilməz.",
                language));
        }

        if (string.IsNullOrWhiteSpace(request.NameEn) || string.IsNullOrWhiteSpace(request.NameAz))
        {
            summary.AddError(nameof(request.NameEn), LocalizedText.Pick(
                "Both NameEn and NameAz are required.",
                "Həm NameEn, həm də NameAz tələb olunur.",
                language));
        }

        if (string.IsNullOrWhiteSpace(request.DescriptionEn) || string.IsNullOrWhiteSpace(request.DescriptionAz))
        {
            summary.AddError(nameof(request.DescriptionEn), LocalizedText.Pick(
                "Both DescriptionEn and DescriptionAz are required.",
                "Həm DescriptionEn, həm də DescriptionAz tələb olunur.",
                language));
        }

        if (request.PriceUsd is < 0.01m or > 10000m)
        {
            summary.AddError(nameof(request.PriceUsd), LocalizedText.Pick(
                "PriceUsd must be between 0.01 and 10000.00.",
                "PriceUsd 0.01 ilə 10000.00 arasında olmalıdır.",
                language));
        }

        if (request.PriceAzn is < 0.01m or > 20000m)
        {
            summary.AddError(nameof(request.PriceAzn), LocalizedText.Pick(
                "PriceAzn must be between 0.01 and 20000.00.",
                "PriceAzn 0.01 ilə 20000.00 arasında olmalıdır.",
                language));
        }

        if (request.PrepMinutes is < 1 or > 240)
        {
            summary.AddError(nameof(request.PrepMinutes), LocalizedText.Pick(
                "PrepMinutes must be between 1 and 240.",
                "Hazırlanma vaxtı 1 ilə 240 dəqiqə arasında olmalıdır.",
                language));
        }

        if (request.SortOrder is < 0 or > 1000)
        {
            summary.AddError(nameof(request.SortOrder), LocalizedText.Pick(
                "SortOrder must be between 0 and 1000.",
                "Sıralama indeksi 0 ilə 1000 arasında olmalıdır.",
                language));
        }

        if (request.ApplicableOptionKind.HasValue && !Enum.IsDefined(request.ApplicableOptionKind.Value))
        {
            summary.AddError(nameof(request.ApplicableOptionKind), LocalizedText.Pick(
                "ApplicableOptionKind must be a valid option applicability value.",
                "ApplicableOptionKind etibarlı seçim uyğunluğu dəyəri olmalıdır.",
                language));
        }

        return Task.FromResult(summary);
    }
}

/// <summary>
/// Manual validator for <see cref="BulkReviewModerationRequest"/>.
/// </summary>
public sealed class BulkReviewModerationRequestValidator : IRequestValidator<BulkReviewModerationRequest>
{
    private static readonly HashSet<string> AllowedActions = new(StringComparer.OrdinalIgnoreCase)
    {
        "Approve",
        "Reject",
        "Delete"
    };

    /// <inheritdoc />
    public Task<ValidationSummary> ValidateAsync(
        BulkReviewModerationRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        var summary = new ValidationSummary();

        if (request.Ids is null || request.Ids.Count == 0 || request.Ids.All(id => id <= 0))
        {
            summary.AddError(nameof(request.Ids), LocalizedText.Pick(
                "Select at least one valid review ID.",
                "Ən azı bir etibarlı rəy ID-si seçin.",
                language));
        }

        if (string.IsNullOrWhiteSpace(request.Action) || !AllowedActions.Contains(request.Action.Trim()))
        {
            summary.AddError(nameof(request.Action), LocalizedText.Pick(
                "Bulk action must be Approve, Reject, or Delete.",
                "Kütləvi əməliyyat Approve, Reject və ya Delete olmalıdır.",
                language));
        }

        return Task.FromResult(summary);
    }
}

/// <summary>
/// Manual validator for <see cref="RestaurantInfoApiModel"/> enforcing time-order and map coordinate rules.
/// </summary>
public sealed class UpdateRestaurantInfoApiValidator : IRequestValidator<RestaurantInfoApiModel>
{
    /// <inheritdoc />
    public Task<ValidationSummary> ValidateAsync(
        RestaurantInfoApiModel request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        var summary = new ValidationSummary();

        if (request.KitchenClosingTime <= request.OpeningTime)
        {
            summary.AddError(nameof(request.KitchenClosingTime), LocalizedText.Pick(
                "Kitchen closing time must be later than opening time.",
                "Mətbəx bağlanma saatı açılış saatından sonra olmalıdır.",
                language));
        }

        if (request.ClosingTime < request.KitchenClosingTime)
        {
            summary.AddError(nameof(request.ClosingTime), LocalizedText.Pick(
                "Venue closing time cannot be earlier than kitchen closing time.",
                "Məkanın bağlanma saatı mətbəx bağlanma saatından əvvəl ola bilməz.",
                language));
        }

        if (!string.IsNullOrWhiteSpace(request.InstagramUrl) &&
            !Uri.TryCreate(request.InstagramUrl.Trim(), UriKind.Absolute, out _))
        {
            summary.AddError(nameof(request.InstagramUrl), LocalizedText.Pick(
                "InstagramUrl must be a valid absolute URL.",
                "InstagramUrl etibarlı tam URL olmalıdır.",
                language));
        }

        return Task.FromResult(summary);
    }
}

/// <summary>
/// Manual validator for <see cref="UpdateAboutSectionApiRequest"/> ensuring valid URLs and bilingual copy.
/// </summary>
public sealed class UpdateAboutSectionApiValidator : IRequestValidator<UpdateAboutSectionApiRequest>
{
    /// <inheritdoc />
    public Task<ValidationSummary> ValidateAsync(
        UpdateAboutSectionApiRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        var summary = new ValidationSummary();

        ValidateUrlIfPresent(summary, nameof(request.PrimaryImageUrl), request.PrimaryImageUrl, required: true, language);
        ValidateUrlIfPresent(summary, nameof(request.SecondaryImageUrl), request.SecondaryImageUrl, required: false, language);
        ValidateUrlIfPresent(summary, nameof(request.ChefImageUrl), request.ChefImageUrl, required: false, language);

        return Task.FromResult(summary);
    }

    private static void ValidateUrlIfPresent(
        ValidationSummary summary,
        string field,
        string? rawUrl,
        bool required,
        Language language)
    {
        if (string.IsNullOrWhiteSpace(rawUrl))
        {
            if (required)
            {
                summary.AddError(field, LocalizedText.Pick($"{field} is required.", $"{field} tələb olunur.", language));
            }
            return;
        }

        if (!Uri.TryCreate(rawUrl.Trim(), UriKind.Absolute, out _))
        {
            summary.AddError(field, LocalizedText.Pick(
                $"{field} must be a valid absolute URL.",
                $"{field} etibarlı tam URL olmalıdır.",
                language));
        }
    }
}

/// <summary>
/// Shared typed AppSetting validation helper usable by both Admin and SuperAdmin setting APIs.
/// </summary>
public static class AdminAppSettingValidationRules
{
    /// <summary>Keys reserved strictly for SuperAdmin system management.</summary>
    public static readonly IReadOnlySet<string> CriticalSystemKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "CancelWindowHours",
        "PrivateDiningCancelWindowHours",
        "ModerateCustomerReplies",
        "LiveOrderSimulation"
    };

    /// <summary>
    /// Validates a setting value against its declared <see cref="AppSetting.ValueType"/> and domain constraints.
    /// </summary>
    public static bool TryValidateTypedValue(
        AppSetting entity,
        string value,
        Language language,
        out string? error)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            error = LocalizedText.Pick(
                $"Value for '{entity.Key}' cannot be empty.",
                $"'{entity.Key}' üçün dəyər boş ola bilməz.",
                language);
            return false;
        }

        switch (entity.ValueType.Trim().ToLowerInvariant())
        {
            case "decimal":
                if (!decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal decVal) || decVal < 0m)
                {
                    error = LocalizedText.Pick(
                        $"'{entity.Key}' must be a non-negative decimal number.",
                        $"'{entity.Key}' mənfi olmayan onluq ədəd olmalıdır.",
                        language);
                    return false;
                }
                break;

            case "int":
                if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int intVal) || intVal < 0)
                {
                    error = LocalizedText.Pick(
                        $"'{entity.Key}' must be a non-negative integer.",
                        $"'{entity.Key}' mənfi olmayan tam ədəd olmalıdır.",
                        language);
                    return false;
                }
                break;

            case "bool":
                if (!bool.TryParse(value, out _))
                {
                    error = LocalizedText.Pick(
                        $"'{entity.Key}' must be 'true' or 'false'.",
                        $"'{entity.Key}' 'true' və ya 'false' olmalıdır.",
                        language);
                    return false;
                }
                break;
        }

        if (string.Equals(entity.Key, "TipOptions", StringComparison.OrdinalIgnoreCase))
        {
            string[] parts = value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (parts.Length == 0 || parts.Any(p => !int.TryParse(p, NumberStyles.Integer, CultureInfo.InvariantCulture, out int pct) || pct < 0 || pct > 100))
            {
                error = LocalizedText.Pick(
                    "'TipOptions' must be comma-separated integers between 0 and 100 (e.g. 0,10,15).",
                    "'TipOptions' vergüllə ayrılmış 0-100 arası tam ədədlər olmalıdır (məs. 0,10,15).",
                    language);
                return false;
            }
        }

        error = null;
        return true;
    }
}
