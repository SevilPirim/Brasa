// File: Controllers/Api/Admin/AdminInboxAndNewsletterController.cs
using System;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Domain.Enums;
using Brasa.Services.Common;
using Brasa.Services.DTOs;
using Brasa.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Brasa.Controllers.Api.Admin;

/// <summary>
/// Admin contact message inbox endpoints (<c>/api/admin/contact</c>).
/// </summary>
[Route("api/admin/contact")]
[ApiExplorerSettings(GroupName = "Admin")]
[Authorize(Policy = "AdminOnly")]
public sealed class AdminContactController : BrasaApiControllerBase
{
    private readonly IAdminInboxAndNewsletterApiService _inboxService;

    /// <summary>
    /// Initializes a new <see cref="AdminContactController"/>.
    /// </summary>
    public AdminContactController(
        IAdminInboxAndNewsletterApiService inboxService,
        ILocalizationService localization)
        : base(localization)
    {
        _inboxService = inboxService;
    }

    /// <summary>Lists contact messages filtered by read state and search term along with total unread count.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(AdminContactInboxApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> List(
        [FromQuery] bool? isRead = null,
        [FromQuery] string? search = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        FromResult(await _inboxService.GetMessagesAsync(isRead, search, page, pageSize, cancellationToken));

    /// <summary>Marks a contact message as read.</summary>
    [HttpPut("{id:int}/read")]
    [ProducesResponseType(typeof(AdminApiContactMessageDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkRead(
        int id,
        CancellationToken cancellationToken = default) =>
        FromResult(await _inboxService.SetMessageReadAsync(id, isRead: true, cancellationToken));

    /// <summary>Marks a contact message as unread.</summary>
    [HttpPut("{id:int}/unread")]
    [ProducesResponseType(typeof(AdminApiContactMessageDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkUnread(
        int id,
        CancellationToken cancellationToken = default) =>
        FromResult(await _inboxService.SetMessageReadAsync(id, isRead: false, cancellationToken));

    /// <summary>Deletes a contact message permanently.</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(
        int id,
        CancellationToken cancellationToken = default) =>
        FromResult(await _inboxService.DeleteMessageAsync(id, cancellationToken));
}

/// <summary>
/// Admin newsletter subscriber listing and formula-safe CSV export (<c>/api/admin/newsletter</c>).
/// </summary>
[Route("api/admin/newsletter")]
[ApiExplorerSettings(GroupName = "Admin")]
[Authorize(Policy = "AdminOnly")]
public sealed class AdminNewsletterController : BrasaApiControllerBase
{
    private readonly IAdminInboxAndNewsletterApiService _newsletterService;

    /// <summary>
    /// Initializes a new <see cref="AdminNewsletterController"/>.
    /// </summary>
    public AdminNewsletterController(
        IAdminInboxAndNewsletterApiService newsletterService,
        ILocalizationService localization)
        : base(localization)
    {
        _newsletterService = newsletterService;
    }

    /// <summary>Lists paginated newsletter subscribers with optional language, active state, and search filters.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<AdminApiNewsletterDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> List(
        [FromQuery] string? search = null,
        [FromQuery] Language? language = null,
        [FromQuery] bool? activeOnly = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        FromResult(await _newsletterService.GetSubscribersAsync(
            search,
            language,
            activeOnly,
            page,
            pageSize,
            cancellationToken));

    /// <summary>Exports filtered newsletter subscribers as a UTF-8 BOM CSV spreadsheet file.</summary>
    [HttpGet("export")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ExportCsv(
        [FromQuery] string? search = null,
        [FromQuery] Language? language = null,
        [FromQuery] bool? activeOnly = null,
        CancellationToken cancellationToken = default)
    {
        byte[] csvBytes = await _newsletterService.ExportSubscribersCsvAsync(
            search,
            language,
            activeOnly,
            cancellationToken);

        string fileName = $"brasa-newsletter-{DateTime.UtcNow:yyyyMMdd-HHmm}.csv";
        return File(csvBytes, "text/csv; charset=utf-8", fileName);
    }
}
