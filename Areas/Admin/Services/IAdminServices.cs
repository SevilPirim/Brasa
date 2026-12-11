// File: Areas/Admin/Services/IAdminServices.cs
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Areas.Admin.Models;
using Brasa.Domain.Entities;
using Brasa.Services.Common;

namespace Brasa.Areas.Admin.Services;

/// <summary>
/// Handles administrator credential verification, lockout enforcement, and claims construction via ASP.NET Core Identity.
/// </summary>
public interface IAdminAuthService
{
    /// <summary>
    /// Verifies credentials against <see cref="ApplicationUser"/> staff records and enforces 5-failure lockout.
    /// </summary>
    Task<Result<ApplicationUser>> AuthenticateAsync(
        string username,
        string password,
        string? clientIp,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Builds an authenticated <see cref="ClaimsPrincipal"/> with current Identity roles for cookie sign-in.
    /// </summary>
    Task<ClaimsPrincipal> CreatePrincipalAsync(ApplicationUser user);
}

/// <summary>
/// Aggregates live operational counts and queue previews for the Admin dashboard.
/// </summary>
public interface IAdminDashboardService
{
    /// <summary>
    /// Loads today's reservations, open orders, pending reviews, unread messages, and catalog KPIs.
    /// </summary>
    Task<DashboardViewModel> GetDashboardAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Provides full CRUD operations for menu categories, dishes, option links, availability, and soft deletion.
/// </summary>
public interface IAdminMenuService
{
    /// <summary>Lists all menu categories with item counts.</summary>
    Task<IReadOnlyList<AdminMenuCategoryRow>> GetCategoriesAsync(CancellationToken cancellationToken = default);

    /// <summary>Builds a category edit view model (new or existing).</summary>
    Task<Result<MenuCategoryEditViewModel>> GetCategoryForEditAsync(int? id, CancellationToken cancellationToken = default);

    /// <summary>Creates or updates a menu category.</summary>
    Task<Result<int>> SaveCategoryAsync(MenuCategoryEditViewModel model, CancellationToken cancellationToken = default);

    /// <summary>Toggles category active visibility.</summary>
    Task<Result<bool>> ToggleCategoryActiveAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Lists menu items matching optional category, search, and soft-delete filters.</summary>
    Task<MenuItemListViewModel> GetItemsAsync(
        int? categoryId,
        string? search,
        bool showDeleted,
        CancellationToken cancellationToken = default);

    /// <summary>Builds a menu item edit view model with categories and all option links.</summary>
    Task<Result<MenuItemEditViewModel>> GetItemForEditAsync(int? id, CancellationToken cancellationToken = default);

    /// <summary>Creates or updates a menu item and synchronizes its option links.</summary>
    Task<Result<int>> SaveItemAsync(MenuItemEditViewModel model, CancellationToken cancellationToken = default);

    /// <summary>Toggles menu item availability.</summary>
    Task<Result<bool>> ToggleItemAvailabilityAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Soft-deletes a menu item.</summary>
    Task<Result> SoftDeleteItemAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Restores a previously soft-deleted menu item.</summary>
    Task<Result> RestoreItemAsync(int id, CancellationToken cancellationToken = default);
}

/// <summary>
/// Manages About CMS narrative, chef highlight, imagery, and dynamic statistic rows.
/// </summary>
public interface IAdminAboutService
{
    /// <summary>Loads the About CMS record and ordered statistics for editing.</summary>
    Task<Result<AboutSectionEditViewModel>> GetAboutForEditAsync(CancellationToken cancellationToken = default);

    /// <summary>Saves About CMS fields and synchronizes added, removed, and reordered statistics.</summary>
    Task<Result> SaveAboutAsync(AboutSectionEditViewModel model, CancellationToken cancellationToken = default);
}
