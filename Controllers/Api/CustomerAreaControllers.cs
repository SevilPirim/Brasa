// File: Controllers/Api/CustomerAreaControllers.cs
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Services.Common;
using Brasa.Services.DTOs;
using Brasa.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Brasa.Controllers.Api;

/// <summary>
/// Customer profile, avatar URL, and saved delivery address management (<c>/api/me/profile</c>, <c>/api/me/addresses</c>).
/// </summary>
[Route("api/me")]
[ApiExplorerSettings(GroupName = "Customer")]
[Authorize(Policy = "CustomerOnly")]
public sealed class MyProfileController : BrasaApiControllerBase
{
    private readonly ICustomerProfileService _profileService;
    private readonly ICurrentUser _currentUser;

    /// <summary>
    /// Initializes a new <see cref="MyProfileController"/>.
    /// </summary>
    public MyProfileController(
        ICustomerProfileService profileService,
        ICurrentUser currentUser,
        ILocalizationService localization)
        : base(localization)
    {
        _profileService = profileService;
        _currentUser = currentUser;
    }

    /// <summary>Returns the signed-in customer's profile details and saved addresses.</summary>
    [HttpGet("profile")]
    [ProducesResponseType(typeof(CustomerProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetProfile(CancellationToken cancellationToken = default) =>
        _currentUser.UserId is not int userId
            ? Unauthorized()
            : FromResult(await _profileService.GetProfileAsync(userId, cancellationToken));

    /// <summary>Updates customer full name, phone, preferred language, marketing opt-in, and notes.</summary>
    [HttpPut("profile")]
    [ProducesResponseType(typeof(CustomerProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> UpdateProfile(
        [FromBody] UpdateCustomerProfileRequest request,
        CancellationToken cancellationToken = default) =>
        _currentUser.UserId is not int userId
            ? Unauthorized()
            : FromResult(await _profileService.UpdateProfileAsync(userId, request, cancellationToken));

    /// <summary>Updates or clears the customer's profile avatar URL.</summary>
    [HttpPut("profile/avatar")]
    [ProducesResponseType(typeof(CustomerProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> UpdateAvatar(
        [FromBody] UpdateAvatarRequest request,
        CancellationToken cancellationToken = default) =>
        _currentUser.UserId is not int userId
            ? Unauthorized()
            : FromResult(await _profileService.UpdateAvatarAsync(userId, request, cancellationToken));

    /// <summary>Lists saved delivery addresses for the signed-in customer.</summary>
    [HttpGet("addresses")]
    [ProducesResponseType(typeof(IReadOnlyList<CustomerAddressDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetAddresses(CancellationToken cancellationToken = default) =>
        _currentUser.UserId is not int userId
            ? Unauthorized()
            : FromResult(await _profileService.GetAddressesAsync(userId, cancellationToken));

    /// <summary>Creates a new saved delivery address (enforcing a single default address).</summary>
    [HttpPost("addresses")]
    [ProducesResponseType(typeof(CustomerAddressDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> CreateAddress(
        [FromBody] SaveCustomerAddressRequest request,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default)
    {
        if (_currentUser.UserId is not int userId)
        {
            return Unauthorized();
        }

        Result<CustomerAddressDto> result = await _profileService.CreateAddressAsync(
            userId,
            request,
            ResolveLanguage(lang),
            cancellationToken);

        return CreatedFromResult(result, dto => $"/api/me/addresses/{dto.Id}");
    }

    /// <summary>Updates an existing saved delivery address owned by the customer.</summary>
    [HttpPut("addresses/{id:int}")]
    [ProducesResponseType(typeof(CustomerAddressDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateAddress(
        int id,
        [FromBody] SaveCustomerAddressRequest request,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        _currentUser.UserId is not int userId
            ? Unauthorized()
            : FromResult(await _profileService.UpdateAddressAsync(userId, id, request, ResolveLanguage(lang), cancellationToken));

    /// <summary>Deletes a saved delivery address owned by the customer.</summary>
    [HttpDelete("addresses/{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteAddress(
        int id,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        _currentUser.UserId is not int userId
            ? Unauthorized()
            : FromResult(await _profileService.DeleteAddressAsync(userId, id, ResolveLanguage(lang), cancellationToken));
}

/// <summary>
/// Customer reservation management endpoints (<c>/api/me/reservations</c>) with 2h/24h self-cancellation rules.
/// </summary>
[Route("api/me/reservations")]
[ApiExplorerSettings(GroupName = "Customer")]
[Authorize(Policy = "CustomerOnly")]
public sealed class MyReservationsController : BrasaApiControllerBase
{
    private readonly IMyReservationsService _reservationsService;
    private readonly ICurrentUser _currentUser;

    /// <summary>
    /// Initializes a new <see cref="MyReservationsController"/>.
    /// </summary>
    public MyReservationsController(
        IMyReservationsService reservationsService,
        ICurrentUser currentUser,
        ILocalizationService localization)
        : base(localization)
    {
        _reservationsService = reservationsService;
        _currentUser = currentUser;
    }

    /// <summary>Creates a table or chef's counter reservation linked to the authenticated customer.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(MyReservationDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(
        [FromBody] CreateMyReservationRequest request,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default)
    {
        if (_currentUser.UserId is not int userId)
        {
            return Unauthorized();
        }

        Result<MyReservationDto> result = await _reservationsService.CreateAsync(
            userId,
            request,
            ResolveLanguage(lang),
            cancellationToken);

        return CreatedFromResult(result, dto => $"/api/me/reservations/{dto.Reservation.Code}");
    }

    /// <summary>Lists the customer's reservations filtered by <c>upcoming</c>, <c>past</c>, <c>cancelled</c>, or <c>all</c>.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<MyReservationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> List(
        [FromQuery] string? filter = null,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        _currentUser.UserId is not int userId
            ? Unauthorized()
            : FromResult(await _reservationsService.ListAsync(userId, filter, ResolveLanguage(lang), cancellationToken));

    /// <summary>Gets details for a specific reservation owned by the caller.</summary>
    [HttpGet("{code}")]
    [ProducesResponseType(typeof(MyReservationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByCode(
        string code,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        _currentUser.UserId is not int userId
            ? Unauthorized()
            : FromResult(await _reservationsService.GetByCodeAsync(userId, code, ResolveLanguage(lang), cancellationToken));

    /// <summary>
    /// Cancels a Confirmed reservation if start time satisfies notice windows (2h normal, 24h private dining 9+ guests).
    /// </summary>
    [HttpPost("{code}/cancel")]
    [ProducesResponseType(typeof(MyReservationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Cancel(
        string code,
        [FromBody] CancelMyReservationRequest request,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        _currentUser.UserId is not int userId
            ? Unauthorized()
            : FromResult(await _reservationsService.CancelAsync(userId, code, request, ResolveLanguage(lang), cancellationToken));

    /// <summary>Downloads an RFC 5545 <c>.ics</c> calendar invite for a reservation owned by the caller.</summary>
    [HttpGet("{code}/ics")]
    [Produces("text/calendar")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DownloadIcs(
        string code,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default)
    {
        if (_currentUser.UserId is not int userId)
        {
            return Unauthorized();
        }

        Result<(string FileName, string Content)> result = await _reservationsService.BuildIcsAsync(
            userId,
            code,
            ResolveLanguage(lang),
            cancellationToken);

        if (result.IsFailure)
        {
            return FromResult(result);
        }

        byte[] bytes = Encoding.UTF8.GetBytes(result.Value.Content);
        return File(bytes, "text/calendar; charset=utf-8", result.Value.FileName);
    }
}

/// <summary>
/// Customer order history, tracking, early cancellation, and one-click cart reorder endpoints (<c>/api/me/orders</c>).
/// </summary>
[Route("api/me/orders")]
[ApiExplorerSettings(GroupName = "Customer")]
[Authorize(Policy = "CustomerOnly")]
public sealed class MyOrdersController : BrasaApiControllerBase
{
    private readonly IMyOrdersService _ordersService;
    private readonly ICurrentUser _currentUser;

    /// <summary>
    /// Initializes a new <see cref="MyOrdersController"/>.
    /// </summary>
    public MyOrdersController(
        IMyOrdersService ordersService,
        ICurrentUser currentUser,
        ILocalizationService localization)
        : base(localization)
    {
        _ordersService = ordersService;
        _currentUser = currentUser;
    }

    /// <summary>Lists paginated orders belonging to the signed-in customer.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedCustomerOrdersResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> List(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        _currentUser.UserId is not int userId
            ? Unauthorized()
            : FromResult(await _ordersService.ListAsync(userId, page, pageSize, ResolveLanguage(lang), cancellationToken));

    /// <summary>Returns full order line snapshots and live progression steps by order number.</summary>
    [HttpGet("{orderNumber}")]
    [ProducesResponseType(typeof(OrderTrackingDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByOrderNumber(
        string orderNumber,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        _currentUser.UserId is not int userId
            ? Unauthorized()
            : FromResult(await _ordersService.GetByOrderNumberAsync(userId, orderNumber, ResolveLanguage(lang), cancellationToken));

    /// <summary>Cancels a customer order strictly while still in <c>Received</c> status.</summary>
    [HttpPost("{orderNumber}/cancel")]
    [ProducesResponseType(typeof(OrderTrackingDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Cancel(
        string orderNumber,
        [FromBody] CancelMyOrderRequest? request = null,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        _currentUser.UserId is not int userId
            ? Unauthorized()
            : FromResult(await _ordersService.CancelAsync(userId, orderNumber, request ?? new CancelMyOrderRequest(), ResolveLanguage(lang), cancellationToken));

    /// <summary>
    /// Adds available lines from a past order back into the customer's active shopping cart,
    /// skipping unavailable/deleted dishes and reporting them in <c>CartResponse.Warnings</c>.
    /// </summary>
    [HttpPost("{orderNumber}/reorder")]
    [ProducesResponseType(typeof(CartResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Reorder(
        string orderNumber,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        _currentUser.UserId is not int userId
            ? Unauthorized()
            : FromResult(await _ordersService.ReorderAsync(userId, orderNumber, ResolveLanguage(lang), cancellationToken));
}

/// <summary>
/// Customer review authorship and reply inspection endpoints (<c>/api/me/reviews</c>, <c>/api/me/replies</c>).
/// </summary>
[Route("api/me")]
[ApiExplorerSettings(GroupName = "Customer")]
[Authorize(Policy = "CustomerOnly")]
public sealed class MyReviewsController : BrasaApiControllerBase
{
    private readonly IMyReviewsService _reviewsService;
    private readonly IReviewReplyService _replyService;
    private readonly ICurrentUser _currentUser;

    /// <summary>
    /// Initializes a new <see cref="MyReviewsController"/>.
    /// </summary>
    public MyReviewsController(
        IMyReviewsService reviewsService,
        IReviewReplyService replyService,
        ICurrentUser currentUser,
        ILocalizationService localization)
        : base(localization)
    {
        _reviewsService = reviewsService;
        _replyService = replyService;
        _currentUser = currentUser;
    }

    /// <summary>Submits a customer review (10-1000 chars, rating 1-5, limited to 1 per 24h, starts Pending).</summary>
    [HttpPost("reviews")]
    [ProducesResponseType(typeof(MyReviewDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateReview(
        [FromBody] UpsertMyReviewRequest request,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default)
    {
        if (_currentUser.UserId is not int userId)
        {
            return Unauthorized();
        }

        Result<MyReviewDto> result = await _reviewsService.CreateAsync(
            userId,
            request,
            ResolveLanguage(lang),
            cancellationToken);

        return CreatedFromResult(result, dto => $"/api/me/reviews/{dto.Id}");
    }

    /// <summary>Lists all non-deleted reviews authored by the signed-in customer across all moderation states.</summary>
    [HttpGet("reviews")]
    [ProducesResponseType(typeof(IReadOnlyList<MyReviewDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ListReviews(
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        _currentUser.UserId is not int userId
            ? Unauthorized()
            : FromResult(await _reviewsService.ListAsync(userId, ResolveLanguage(lang), cancellationToken));

    /// <summary>Edits the customer's own review, resetting status to <c>Pending</c> and stamping <c>EditedAtUtc</c>.</summary>
    [HttpPut("reviews/{id:int}")]
    [ProducesResponseType(typeof(MyReviewDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateReview(
        int id,
        [FromBody] UpsertMyReviewRequest request,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        _currentUser.UserId is not int userId
            ? Unauthorized()
            : FromResult(await _reviewsService.UpdateAsync(userId, id, request, ResolveLanguage(lang), cancellationToken));

    /// <summary>Soft-deletes the customer's own review.</summary>
    [HttpDelete("reviews/{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteReview(
        int id,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        _currentUser.UserId is not int userId
            ? Unauthorized()
            : FromResult(await _reviewsService.DeleteAsync(userId, id, ResolveLanguage(lang), cancellationToken));

    /// <summary>Lists all non-deleted review replies written by the signed-in customer.</summary>
    [HttpGet("replies")]
    [ProducesResponseType(typeof(IReadOnlyList<ReviewReplyDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ListMyReplies(CancellationToken cancellationToken = default) =>
        _currentUser.UserId is not int userId
            ? Unauthorized()
            : FromResult(await _replyService.GetMyRepliesAsync(userId, cancellationToken));

    /// <summary>Lists all replies under the customer's own review, including unmoderated Pending entries.</summary>
    [HttpGet("reviews/{id:int}/replies")]
    [ProducesResponseType(typeof(IReadOnlyList<ReviewReplyDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ListRepliesForMyReview(
        int id,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        _currentUser.UserId is not int userId
            ? Unauthorized()
            : FromResult(await _replyService.GetRepliesForMyReviewAsync(userId, id, ResolveLanguage(lang), cancellationToken));
}
