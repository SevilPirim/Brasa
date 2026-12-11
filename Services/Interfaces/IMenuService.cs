// File: Services/Interfaces/IMenuService.cs
using System.Threading;
using System.Threading.Tasks;
using Brasa.Domain.Enums;
using Brasa.Services.Common;
using Brasa.Services.DTOs;

namespace Brasa.Services.Interfaces;

/// <summary>
/// Provides localized menu catalog queries, dietary filtering, and customizable item details.
/// </summary>
public interface IMenuService
{
    /// <summary>
    /// Returns active categories and dishes matching category, dietary, and search filters.
    /// </summary>
    Task<Result<MenuResponseDto>> GetMenuAsync(
        MenuFilterRequest request,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns full dish details and linked customization options by numeric dish ID.
    /// </summary>
    Task<Result<MenuItemDetailDto>> GetItemDetailsAsync(
        int id,
        Language language,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns full dish details and linked customization options by dish slug.
    /// </summary>
    Task<Result<MenuItemDetailDto>> GetItemDetailsBySlugAsync(
        string slug,
        Language language,
        CancellationToken cancellationToken = default);
}
