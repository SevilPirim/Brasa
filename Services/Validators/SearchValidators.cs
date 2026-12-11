// File: Services/Validators/SearchValidators.cs
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Domain.Entities;
using Brasa.Domain.Enums;
using Brasa.Services.Common;
using Brasa.Services.DTOs;
using Brasa.Services.Search;

namespace Brasa.Services.Validators;

/// <summary>
/// Manual localized validator for <see cref="SearchRequest"/>.
/// </summary>
public sealed class SearchRequestValidator : IRequestValidator<SearchRequest>
{
    /// <inheritdoc />
    public Task<ValidationSummary> ValidateAsync(
        SearchRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var summary = new ValidationSummary();
        string q = request.Q?.Trim() ?? string.Empty;

        if (q.Length < 2)
        {
            summary.AddError("q", LocalizedText.Pick(
                "Search query must be at least 2 characters long.",
                "Axtarış sorğusu ən azı 2 simvol uzunluğunda olmalıdır.",
                language));
        }
        else if (q.Length > 60)
        {
            summary.AddError("q", LocalizedText.Pick(
                "Search query cannot exceed 60 characters.",
                "Axtarış sorğusu 60 simvoldan artıq ola bilməz.",
                language));
        }
        else
        {
            IReadOnlyList<string> tokens = TextNormalizer.Tokenize(q);
            if (tokens.Count == 0)
            {
                summary.AddError("q", LocalizedText.Pick(
                    "Search query must contain at least one letter or number.",
                    "Axtarış sorğusu ən azı bir hərf və ya rəqəm daxil etməlidir.",
                    language));
            }
        }

        if (request.Take is < 1 or > 30)
        {
            summary.AddError("take", LocalizedText.Pick(
                "Take count must be between 1 and 30.",
                "Nəticə sayı (take) 1 ilə 30 arasında olmalıdır.",
                language));
        }

        if (request.MaxPrice.HasValue && (request.MaxPrice.Value <= 0m || request.MaxPrice.Value > 20000m))
        {
            summary.AddError("maxPrice", LocalizedText.Pick(
                "Maximum price must be between 0.01 and 20000.00.",
                "Maksimum qiymət 0.01 ilə 20000.00 arasında olmalıdır.",
                language));
        }

        if (!string.IsNullOrWhiteSpace(request.Category) && request.Category.Trim().Length > 60)
        {
            summary.AddError("category", LocalizedText.Pick(
                "Category filter cannot exceed 60 characters.",
                "Kateqoriya filtri 60 simvoldan artıq ola bilməz.",
                language));
        }

        if (!Enum.IsDefined(typeof(SearchSortOption), request.Sort))
        {
            summary.AddError("sort", LocalizedText.Pick(
                "Sort must be one of relevance, priceAsc, priceDesc, or fastest.",
                "Sıralama relevance, priceAsc, priceDesc və ya fastest dəyərlərindən biri olmalıdır.",
                language));
        }

        return Task.FromResult(summary);
    }
}
