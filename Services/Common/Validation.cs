// File: Services/Common/Validation.cs
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Domain.Enums;

namespace Brasa.Services.Common;

/// <summary>
/// Accumulates field-level validation failures in a FluentValidation-compatible style.
/// </summary>
public sealed class ValidationSummary
{
    private readonly Dictionary<string, List<string>> _errors = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>True when no validation errors have been recorded.</summary>
    public bool IsValid => _errors.Count == 0;

    /// <summary>
    /// Adds a validation message for a specific property or field path.
    /// </summary>
    public void AddError(string field, string message)
    {
        if (!_errors.TryGetValue(field, out List<string>? list))
        {
            list = new List<string>();
            _errors[field] = list;
        }

        list.Add(message);
    }

    /// <summary>
    /// Adds a validation error when <paramref name="condition"/> evaluates to false.
    /// </summary>
    public void Must(bool condition, string field, string message)
    {
        if (!condition)
        {
            AddError(field, message);
        }
    }

    /// <summary>
    /// Materializes recorded errors as an immutable dictionary.
    /// </summary>
    public IReadOnlyDictionary<string, string[]> ToDictionary() =>
        _errors.ToDictionary(
            kvp => kvp.Key,
            kvp => kvp.Value.ToArray(),
            StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Returns the first validation message or a generic fallback summary.
    /// </summary>
    public string GetSummaryMessage(Language language)
    {
        string? first = _errors.Values.SelectMany(v => v).FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(first))
        {
            return first;
        }

        return language == Language.Az
            ? "Daxil edilmiş məlumatlar yoxlanışdan keçmədi."
            : "One or more validation errors occurred.";
    }
}

/// <summary>
/// Contract for localized request validators executed prior to service mutations.
/// </summary>
/// <typeparam name="TRequest">Request model type.</typeparam>
public interface IRequestValidator<in TRequest>
{
    /// <summary>
    /// Validates <paramref name="request"/> for the active UI <paramref name="language"/>.
    /// </summary>
    Task<ValidationSummary> ValidateAsync(
        TRequest request,
        Language language,
        CancellationToken cancellationToken = default);
}
