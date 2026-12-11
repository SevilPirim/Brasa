// File: Controllers/Api/SuperAdmin/SuperAdminAdminsController.cs
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Services.Common;
using Brasa.Services.DTOs;
using Brasa.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Brasa.Controllers.Api.SuperAdmin;

/// <summary>
/// SuperAdmin staff account management (<c>/api/superadmin/admins/**</c>) with strict self-protection and last-SuperAdmin guards.
/// </summary>
[Route("api/superadmin/admins")]
[ApiExplorerSettings(GroupName = "SuperAdmin")]
[Authorize(Policy = "SuperAdminOnly")]
public sealed class SuperAdminAdminsController : BrasaApiControllerBase
{
    private readonly ISuperAdminAdminService _adminService;
    private readonly ICurrentUser _currentUser;

    /// <summary>
    /// Initializes a new <see cref="SuperAdminAdminsController"/>.
    /// </summary>
    public SuperAdminAdminsController(
        ISuperAdminAdminService adminService,
        ICurrentUser currentUser,
        ILocalizationService localization)
        : base(localization)
    {
        _adminService = adminService;
        _currentUser = currentUser;
    }

    /// <summary>Lists all Admin and SuperAdmin accounts with active refresh session counts.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<SuperAdminUserDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> List(CancellationToken cancellationToken = default) =>
        FromResult(await _adminService.GetAdminsAsync(cancellationToken));

    /// <summary>Provisions a new staff administrator account with temporary password and assigned role.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(SuperAdminUserDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(
        [FromBody] CreateAdminUserRequest request,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default)
    {
        if (_currentUser.UserId is not int actorUserId)
        {
            return Unauthorized();
        }

        Result<SuperAdminUserDto> result = await _adminService.CreateAdminAsync(
            actorUserId,
            request,
            ResolveLanguage(lang),
            cancellationToken);

        return CreatedFromResult(result, dto => $"/api/superadmin/admins/{dto.Id}");
    }

    /// <summary>Transitions an account's role (<c>Admin</c> &lt;-&gt; <c>Customer</c>), blocking self-demotion and last-SuperAdmin removal.</summary>
    [HttpPut("{id:int}/role")]
    [ProducesResponseType(typeof(SuperAdminUserDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ChangeRole(
        int id,
        [FromBody] ChangeUserRoleRequest request,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        _currentUser.UserId is not int actorUserId
            ? Unauthorized()
            : FromResult(await _adminService.ChangeRoleAsync(
                actorUserId,
                id,
                request,
                ResolveLanguage(lang),
                cancellationToken));

    /// <summary>Enables or disables an admin account and revokes active refresh tokens when disabled.</summary>
    [HttpPut("{id:int}/active")]
    [ProducesResponseType(typeof(SuperAdminUserDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SetActive(
        int id,
        [FromBody] SetAccountActiveRequest request,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        _currentUser.UserId is not int actorUserId
            ? Unauthorized()
            : FromResult(await _adminService.SetActiveAsync(
                actorUserId,
                id,
                request,
                ResolveLanguage(lang),
                cancellationToken));

    /// <summary>Resets an administrator account's temporary password and revokes active refresh sessions.</summary>
    [HttpPost("{id:int}/reset-password")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ResetPassword(
        int id,
        [FromBody] ResetAdminPasswordRequest request,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        _currentUser.UserId is not int actorUserId
            ? Unauthorized()
            : FromResult(await _adminService.ResetPasswordAsync(
                actorUserId,
                id,
                request,
                ResolveLanguage(lang),
                cancellationToken));

    /// <summary>Soft-deletes an admin account (<c>IsActive=false</c>, revokes tokens) with optional email/profile anonymization.</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(typeof(DeleteAdminResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SoftDelete(
        int id,
        [FromQuery] bool anonymize = false,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        _currentUser.UserId is not int actorUserId
            ? Unauthorized()
            : FromResult(await _adminService.SoftDeleteAdminAsync(
                actorUserId,
                id,
                anonymize,
                ResolveLanguage(lang),
                cancellationToken));
}
