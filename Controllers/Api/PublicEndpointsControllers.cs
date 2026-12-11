// File: Controllers/Api/PublicEndpointsControllers.cs
using System.Threading;
using System.Threading.Tasks;
using Brasa.Domain.Enums;
using Brasa.Infrastructure.Extensions;
using Brasa.Services.Common;
using Brasa.Services.DTOs;
using Brasa.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Brasa.Controllers.Api;

/// <summary>
/// Public guest review listing, summary statistics, moderated review submission, and review reply endpoints.
/// </summary>
[Route("api/reviews")]
[ApiExplorerSettings(GroupName = "Public")]
public sealed class ReviewsController : BrasaApiControllerBase
{
    private readonly IReviewService _reviewService;
    private readonly IReviewReplyService _replyService;
    private readonly ICurrentUser _currentUser;

    /// <summary>
    /// Initializes a new <see cref="ReviewsController"/>.
    /// </summary>
    public ReviewsController(
        IReviewService reviewService,
        IReviewReplyService replyService,
        ICurrentUser currentUser,
        ILocalizationService localization)
        : base(localization)
    {
        _reviewService = reviewService;
        _replyService = replyService;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Returns approved guest reviews alongside approved replies (official restaurant replies highlighted first),
    /// aggregate average rating rounded to 1 decimal, total count, and per-star distribution.
    /// </summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PublicReviewsResponseDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetApproved(
        [FromQuery] int? rating = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        FromResult(await _reviewService.GetPublicReviewsAsync(
            ResolveLanguage(lang),
            rating,
            page,
            pageSize,
            cancellationToken));

    /// <summary>
    /// Returns aggregate rating metrics across approved reviews.
    /// </summary>
    [HttpGet("summary")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ReviewSummaryDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSummary(CancellationToken cancellationToken = default) =>
        FromResult(await _reviewService.GetSummaryAsync(cancellationToken));

    /// <summary>
    /// Submits a new public guest review into the moderation queue (<c>Pending</c> status).
    /// </summary>
    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting(WebApplicationBuilderExtensions.FormSubmitRateLimitPolicy)]
    [ProducesResponseType(typeof(ReviewDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Submit(
        [FromBody] SubmitReviewRequest request,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default)
    {
        Result<ReviewDto> result = await _reviewService.SubmitReviewAsync(
            request,
            ResolveLanguage(lang),
            cancellationToken);

        return CreatedFromResult(result, dto => $"/api/reviews/{dto.Id}");
    }

    /// <summary>
    /// Posts a reply beneath an approved guest review (depth 1).
    /// Admin/SuperAdmin replies publish immediately as <c>Approved</c> + <c>IsOfficial = true</c>;
    /// Customer replies start <c>Pending</c> when <c>ModerateCustomerReplies</c> is enabled.
    /// </summary>
    [HttpPost("{reviewId:int}/replies")]
    [Authorize]
    [EnableRateLimiting(WebApplicationBuilderExtensions.PublicPostRateLimitPolicy)]
    [ProducesResponseType(typeof(ReviewReplyDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> CreateReply(
        int reviewId,
        [FromBody] CreateReviewReplyRequest request,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default)
    {
        if (_currentUser.UserId is not int userId)
        {
            return Unauthorized();
        }

        Result<ReviewReplyDto> result = await _replyService.CreateReplyAsync(
            userId,
            _currentUser.Role ?? UserRoleNames.Customer,
            reviewId,
            request,
            ResolveLanguage(lang),
            cancellationToken);

        return CreatedFromResult(result, dto => $"/api/reviews/{reviewId}/replies/{dto.Id}");
    }

    /// <summary>
    /// Soft-deletes a review reply. Permitted for the reply author, owner of the parent review, Admin, or SuperAdmin.
    /// </summary>
    [HttpDelete("replies/{replyId:int}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteReply(
        int replyId,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default)
    {
        if (_currentUser.UserId is not int userId)
        {
            return Unauthorized();
        }

        return FromResult(await _replyService.DeleteReplyAsync(
            userId,
            _currentUser.Role ?? UserRoleNames.Customer,
            replyId,
            ResolveLanguage(lang),
            cancellationToken));
    }
}

/// <summary>
/// Restaurant contact information and public inquiry submission endpoints.
/// </summary>
[Route("api/contact")]
[ApiExplorerSettings(GroupName = "Public")]
public sealed class ContactController : BrasaApiControllerBase
{
    private readonly IRestaurantInfoService _infoService;
    private readonly IContactService _contactService;

    /// <summary>
    /// Initializes a new <see cref="ContactController"/>.
    /// </summary>
    public ContactController(
        IRestaurantInfoService infoService,
        IContactService contactService,
        ILocalizationService localization)
        : base(localization)
    {
        _infoService = infoService;
        _contactService = contactService;
    }

    /// <summary>
    /// Returns localized venue address, phone, email, working hours, map coordinates, and live open status.
    /// </summary>
    [HttpGet("info")]
    [ProducesResponseType(typeof(RestaurantInfoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetInfo(
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        FromResult(await _infoService.GetInfoAsync(ResolveLanguage(lang), cancellationToken));

    /// <summary>
    /// Submits a public contact message protected by honeypot verification and IP rate limiting.
    /// </summary>
    [HttpPost]
    [EnableRateLimiting(WebApplicationBuilderExtensions.FormSubmitRateLimitPolicy)]
    [ProducesResponseType(typeof(ContactSubmissionDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> SubmitMessage(
        [FromBody] SubmitContactRequest request,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default)
    {
        Result<ContactSubmissionDto> result = await _contactService.SubmitMessageAsync(
            request,
            ResolveClientKey(),
            ResolveLanguage(lang),
            cancellationToken);

        return CreatedFromResult(result, dto => $"/api/contact/{dto.Id}");
    }
}

/// <summary>
/// Newsletter mailing-list signup endpoint.
/// </summary>
[Route("api/newsletter")]
[ApiExplorerSettings(GroupName = "Public")]
public sealed class NewsletterController : BrasaApiControllerBase
{
    private readonly INewsletterService _newsletterService;

    /// <summary>
    /// Initializes a new <see cref="NewsletterController"/>.
    /// </summary>
    public NewsletterController(INewsletterService newsletterService, ILocalizationService localization)
        : base(localization)
    {
        _newsletterService = newsletterService;
    }

    /// <summary>
    /// Subscribes an email address idempotently and issues a first-visit complimentary dessert voucher code.
    /// </summary>
    [HttpPost("subscribe")]
    [EnableRateLimiting(WebApplicationBuilderExtensions.FormSubmitRateLimitPolicy)]
    [ProducesResponseType(typeof(NewsletterSubscriptionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Subscribe(
        [FromBody] SubscribeNewsletterRequest request,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        FromResult(await _newsletterService.SubscribeAsync(request, ResolveLanguage(lang), cancellationToken));
}

/// <summary>
/// Bilingual About CMS content endpoint.
/// </summary>
[Route("api/about")]
[ApiExplorerSettings(GroupName = "Public")]
public sealed class AboutController : BrasaApiControllerBase
{
    private readonly IAboutService _aboutService;

    /// <summary>
    /// Initializes a new <see cref="AboutController"/>.
    /// </summary>
    public AboutController(IAboutService aboutService, ILocalizationService localization)
        : base(localization)
    {
        _aboutService = aboutService;
    }

    /// <summary>
    /// Returns localized story copy, fire philosophy, chef highlight, and key stats.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(AboutSectionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAbout(
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        FromResult(await _aboutService.GetAboutAsync(ResolveLanguage(lang), cancellationToken));
}

/// <summary>
/// Digital gift card configuration and balance lookup endpoints.
/// </summary>
[Route("api/giftcards")]
[ApiExplorerSettings(GroupName = "Public")]
public sealed class GiftCardsController : BrasaApiControllerBase
{
    private readonly IGiftCardService _giftCardService;

    /// <summary>
    /// Initializes a new <see cref="GiftCardsController"/>.
    /// </summary>
    public GiftCardsController(IGiftCardService giftCardService, ILocalizationService localization)
        : base(localization)
    {
        _giftCardService = giftCardService;
    }

    /// <summary>
    /// Returns localized digital gift card denomination and currency formatting.
    /// </summary>
    [HttpGet("options")]
    [ProducesResponseType(typeof(GiftCardConfigDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetOptions(
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        FromResult(await _giftCardService.GetConfigAsync(ResolveLanguage(lang), cancellationToken));

    /// <summary>
    /// Looks up a gift card balance and status by code (<c>GC-XXXX-XXXX</c>).
    /// </summary>
    [HttpGet("{code}")]
    [EnableRateLimiting(WebApplicationBuilderExtensions.PublicPostRateLimitPolicy)]
    [ProducesResponseType(typeof(GiftCardLookupDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Lookup(
        string code,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default) =>
        FromResult(await _giftCardService.LookupByCodeAsync(code, ResolveLanguage(lang), cancellationToken));
}
