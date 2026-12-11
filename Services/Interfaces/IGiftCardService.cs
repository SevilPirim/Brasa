// File: Services/Interfaces/IGiftCardService.cs
using System.Threading;
using System.Threading.Tasks;
using Brasa.Domain.Enums;
using Brasa.Services.Common;
using Brasa.Services.DTOs;

namespace Brasa.Services.Interfaces;

/// <summary>
/// Exposes digital gift card denomination settings and code balance lookup.
/// </summary>
public interface IGiftCardService
{
    /// <summary>
    /// Returns the configured digital gift card denomination and localized description.
    /// </summary>
    Task<Result<GiftCardConfigDto>> GetConfigAsync(
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Looks up an issued gift card by its unique code (<c>GC-XXXX-XXXX</c>).
    /// </summary>
    Task<Result<GiftCardLookupDto>> LookupByCodeAsync(
        string code,
        Language language,
        CancellationToken cancellationToken = default);
}
