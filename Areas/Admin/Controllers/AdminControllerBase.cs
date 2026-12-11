// File: Areas/Admin/Controllers/AdminControllerBase.cs
using System.Collections.Generic;
using Brasa.Domain.Enums;
using Brasa.Services.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Brasa.Areas.Admin.Controllers;

/// <summary>
/// Base MVC controller for protected BRASA administration pages with shared flash message and validation helpers.
/// </summary>
[Area("Admin")]
[ApiExplorerSettings(IgnoreApi = true)]
[Authorize(Roles = $"{UserRoleNames.SuperAdmin},{UserRoleNames.Admin}")]
public abstract class AdminControllerBase : Controller
{
    /// <summary>TempData key storing success flash notifications.</summary>
    public const string SuccessFlashKey = "AdminSuccess";

    /// <summary>TempData key storing error flash notifications.</summary>
    public const string ErrorFlashKey = "AdminError";

    /// <summary>Signed-in administrator username for audit logging.</summary>
    protected string ActorName => User.Identity?.Name ?? "admin";

    /// <summary>Whether the active Admin UI language is Azerbaijani.</summary>
    protected bool IsAz => Services.AdminL10n.IsAz(HttpContext);

    /// <summary>Selects Azerbaijani or English text for the current Admin request.</summary>
    protected string Pick(string az, string en) => Services.AdminL10n.Pick(IsAz, az, en);

    /// <summary>Stores a success notification in <c>TempData</c>.</summary>
    protected void SetSuccessFlash(string message) => TempData[SuccessFlashKey] = message;

    /// <summary>Stores an error notification in <c>TempData</c>.</summary>
    protected void SetErrorFlash(string message) => TempData[ErrorFlashKey] = message;

    /// <summary>
    /// Copies <see cref="Result"/> validation/failure messages into <see cref="ControllerBase.ModelState"/>.
    /// </summary>
    protected void ApplyResultErrors(Result result)
    {
        if (result.ValidationErrors.Count > 0)
        {
            foreach (KeyValuePair<string, string[]> entry in result.ValidationErrors)
            {
                foreach (string error in entry.Value)
                {
                    ModelState.AddModelError(entry.Key, error);
                }
            }

            return;
        }

        if (!string.IsNullOrWhiteSpace(result.ErrorMessage))
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage);
        }
    }
}
