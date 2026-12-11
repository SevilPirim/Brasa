// File: Controllers/Api/Admin/AdminReviewsController.cs
using System.Threading;
using System.Threading.Tasks;
using Brasa.Domain.Enums;
using Brasa.Services.Common;
using Brasa.Services.DTOs;
using Brasa.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Brasa.Controllers.Api.Admin;

/// <summary>
/// Admin moderation API for guest reviews, bulk decisions, staff notes, customer replies, and official responses.
/// </summary>
[Route("api/admin/reviews")]
[ApiExplorerSettings(GroupName = "Admin")]
[Authorize(Policy = "AdminOnly")]
public sealed class AdminReviewsController : BrasaApiControllerBase
{
    private readonly IAdminReviewsApiService _reviewsService;

    /// <summary>
    /// Initializes a new <see cref="AdminReviewsController"/>.
    /// </summary>
    public AdminReviewsController(
        IAdminReviewsApiService reviewsService,
        ILocalizationService localization)
        : base(localization)
    {
        _reviewsService = reviewsService;
    }

    /// <summary>Lists reviews filtered by moderation status, search term, and soft-deleted visibility.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<AdminApiReviewDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> List(
        [FromQuery] ReviewStatus? status = null,
        [FromQuery] string? search = null,
        [FromQuery] bool includeDeleted = false,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        FromResult(await _reviewsService.ListAsync(
            status,
            search,
            includeDeleted,
            page,
            pageSize,
            ResolveLanguage(lang),
            cancellationToken));

    /// <summary>Approves a review for public display.</summary>
    [HttpPut("{id:int}/approve")]
    [ProducesResponseType(typeof(AdminApiReviewDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Approve(
        int id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] ReviewModerationNoteRequest? request = null,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        FromResult(await _reviewsService.ModerateAsync(
            id,
            ReviewStatus.Approved,
            request?.Note,
            ResolveLanguage(lang),
            cancellationToken));

    /// <summary>Rejects a review and stores an optional moderation note.</summary>
    [HttpPut("{id:int}/reject")]
    [ProducesResponseType(typeof(AdminApiReviewDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Reject(
        int id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] ReviewModerationNoteRequest? request = null,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        FromResult(await _reviewsService.ModerateAsync(
            id,
            ReviewStatus.Rejected,
            request?.Note,
            ResolveLanguage(lang),
            cancellationToken));

    /// <summary>Soft-deletes a guest review.</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(
        int id,
        CancellationToken cancellationToken = default) =>
        FromResult(await _reviewsService.SoftDeleteAsync(id, cancellationToken));

    /// <summary>Applies bulk Approve, Reject, or Delete moderation across multiple review IDs.</summary>
    [HttpPost("bulk")]
    [ProducesResponseType(typeof(int), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> BulkModerate(
        [FromBody] BulkReviewModerationRequest request,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        FromResult(await _reviewsService.BulkModerateAsync(request, ResolveLanguage(lang), cancellationToken));

    /// <summary>Updates the internal or guest-visible staff note attached to a review.</summary>
    [HttpPut("{id:int}/note")]
    [ProducesResponseType(typeof(AdminApiReviewDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateAdminNote(
        int id,
        [FromBody] UpdateReviewAdminNoteRequest request,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        FromResult(await _reviewsService.UpdateAdminNoteAsync(id, request, ResolveLanguage(lang), cancellationToken));

    /// <summary>Lists pending customer replies awaiting staff moderation.</summary>
    [HttpGet("replies/pending")]
    [ProducesResponseType(typeof(PagedResult<AdminApiReviewReplyDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetPendingReplies(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        FromResult(await _reviewsService.GetPendingRepliesAsync(page, pageSize, cancellationToken));

    /// <summary>Approves a pending guest review reply.</summary>
    [HttpPut("replies/{id:int}/approve")]
    [ProducesResponseType(typeof(ReviewReplyDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ApproveReply(
        int id,
        CancellationToken cancellationToken = default) =>
        FromResult(await _reviewsService.ModerateReplyAsync(id, ReviewStatus.Approved, cancellationToken));

    /// <summary>Rejects a review reply.</summary>
    [HttpPut("replies/{id:int}/reject")]
    [ProducesResponseType(typeof(ReviewReplyDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RejectReply(
        int id,
        CancellationToken cancellationToken = default) =>
        FromResult(await _reviewsService.ModerateReplyAsync(id, ReviewStatus.Rejected, cancellationToken));

    /// <summary>Soft-deletes a review reply.</summary>
    [HttpDelete("replies/{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteReply(
        int id,
        CancellationToken cancellationToken = default) =>
        FromResult(await _reviewsService.SoftDeleteReplyAsync(id, cancellationToken));

    /// <summary>Posts an immediate official approved response beneath an approved review.</summary>
    [HttpPost("{id:int}/official-reply")]
    [ProducesResponseType(typeof(ReviewReplyDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> PostOfficialReply(
        int id,
        [FromBody] CreateReviewReplyRequest request,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default)
    {
        Result<ReviewReplyDto> result = await _reviewsService.PostOfficialReplyAsync(
            id,
            request,
            ResolveLanguage(lang),
            cancellationToken);

        return CreatedFromResult(result, dto => $"/api/reviews/{dto.ReviewId}");
    }
}
