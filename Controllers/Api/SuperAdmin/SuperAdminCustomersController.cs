// File: Controllers/Api/SuperAdmin/SuperAdminCustomersController.cs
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
/// SuperAdmin customer account directory and GDPR-compliant profile anonymization endpoints (<c>/api/superadmin/customers/**</c>).
/// </summary>
[Route("api/superadmin/customers")]
[ApiExplorerSettings(GroupName = "SuperAdmin")]
[Authorize(Policy = "SuperAdminOnly")]
public sealed class SuperAdminCustomersController : BrasaApiControllerBase
{
    private readonly ISuperAdminCustomerService _customerService;

    /// <summary>
    /// Initializes a new <see cref="SuperAdminCustomersController"/>.
    /// </summary>
    public SuperAdminCustomersController(
        ISuperAdminCustomerService customerService,
        ILocalizationService localization)
        : base(localization)
    {
        _customerService = customerService;
    }

    /// <summary>Lists paginated customer accounts with reservation, order, and review counts.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<SuperAdminCustomerSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> List(
        [FromQuery] string? search = null,
        [FromQuery] bool? isActive = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        FromResult(await _customerService.ListCustomersAsync(search, isActive, page, pageSize, cancellationToken));

    /// <summary>Gets full customer profile, saved addresses, lifetime spending, and engagement counts.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(SuperAdminCustomerDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        int id,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        FromResult(await _customerService.GetCustomerByIdAsync(id, ResolveLanguage(lang), cancellationToken));

    /// <summary>Enables or disables a customer account and revokes active refresh sessions when disabled.</summary>
    [HttpPut("{id:int}/active")]
    [ProducesResponseType(typeof(SuperAdminCustomerSummaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetActive(
        int id,
        [FromBody] SetAccountActiveRequest request,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        FromResult(await _customerService.SetCustomerActiveAsync(id, request, ResolveLanguage(lang), cancellationToken));

    /// <summary>Performs GDPR-style anonymization of personal profile/address/login data while retaining financial order ledger rows.</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(typeof(CustomerGdprAnonymizeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Anonymize(
        int id,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        FromResult(await _customerService.AnonymizeCustomerAsync(id, ResolveLanguage(lang), cancellationToken));
}
