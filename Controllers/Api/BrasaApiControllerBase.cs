// File: Controllers/Api/BrasaApiControllerBase.cs
using System;
using System.Diagnostics;
using System.Linq;
using Brasa.Domain.Enums;
using Brasa.Infrastructure.Filters;
using Brasa.Services.Common;
using Brasa.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Brasa.Controllers.Api;

/// <summary>
/// Base controller providing localized language resolution, standardized ProblemDetails mapping,
/// and client key extraction across all BRASA API endpoints.
/// </summary>
[ApiController]
[ServiceFilter(typeof(ModelStateValidationFilter))]
[Produces("application/json")]
public abstract class BrasaApiControllerBase : ControllerBase
{
    /// <summary>
    /// Initializes a new <see cref="BrasaApiControllerBase"/>.
    /// </summary>
    protected BrasaApiControllerBase(ILocalizationService localization)
    {
        Localization = localization;
    }

    /// <summary>Request localization service.</summary>
    protected ILocalizationService Localization { get; }

    /// <summary>
    /// Resolves effective language from explicit query parameter, cookie, or <c>Accept-Language</c> header.
    /// </summary>
    protected Language ResolveLanguage(string? lang) =>
        string.IsNullOrWhiteSpace(lang)
            ? Localization.GetCurrentLanguage()
            : Localization.ParseLanguage(lang, Localization.GetCurrentLanguage());

    /// <summary>
    /// Extracts the authoritative remote client IP identifier for rate limiting.
    /// </summary>
    protected string ResolveClientKey() =>
        HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    /// <summary>
    /// Converts a <see cref="Result{T}"/> into a standard HTTP response or RFC 7807 <see cref="ProblemDetails"/>.
    /// </summary>
    protected IActionResult FromResult<T>(Result<T> result)
    {
        if (result.IsSuccess && result.Value is not null)
        {
            return Ok(result.Value);
        }

        return MapFailure(result);
    }

    /// <summary>
    /// Converts a non-generic <see cref="Result"/> into <c>200 OK</c> or RFC 7807 <see cref="ProblemDetails"/>.
    /// </summary>
    protected IActionResult FromResult(Result result)
    {
        if (result.IsSuccess)
        {
            return Ok();
        }

        return MapFailure(result);
    }

    /// <summary>
    /// Converts a creation <see cref="Result{T}"/> into <c>201 Created</c> or RFC 7807 <see cref="ProblemDetails"/>.
    /// </summary>
    protected IActionResult CreatedFromResult<T>(Result<T> result, Func<T, string>? locationFactory = null)
    {
        if (result.IsSuccess && result.Value is not null)
        {
            string location = locationFactory?.Invoke(result.Value) ?? string.Empty;
            return Created(location, result.Value);
        }

        return MapFailure(result);
    }

    private IActionResult MapFailure(Result result)
    {
        string traceId = Activity.Current?.Id ?? HttpContext.TraceIdentifier;

        if (result.ErrorKind == ErrorKind.Validation)
        {
            var validationProblem = new ValidationProblemDetails(
                result.ValidationErrors.ToDictionary(kvp => kvp.Key, kvp => kvp.Value))
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Validation failed",
                Detail = result.ErrorMessage ?? "One or more validation errors occurred.",
                Instance = HttpContext.Request.Path
            };
            validationProblem.Extensions["errorCode"] = result.ErrorCode ?? "VALIDATION_ERROR";
            validationProblem.Extensions["traceId"] = traceId;
            return BadRequest(validationProblem);
        }

        int statusCode = result.ErrorKind switch
        {
            ErrorKind.NotFound => StatusCodes.Status404NotFound,
            ErrorKind.Conflict => StatusCodes.Status409Conflict,
            ErrorKind.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorKind.Forbidden => StatusCodes.Status403Forbidden,
            ErrorKind.Locked => StatusCodes.Status423Locked,
            ErrorKind.Unexpected => StatusCodes.Status500InternalServerError,
            _ => StatusCodes.Status400BadRequest
        };

        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = result.ErrorKind switch
            {
                ErrorKind.NotFound => "Resource not found",
                ErrorKind.Conflict => "Request conflict",
                ErrorKind.Unauthorized => "Unauthorized",
                ErrorKind.Forbidden => "Forbidden",
                ErrorKind.Locked => "Account locked",
                ErrorKind.Unexpected => "Server error",
                _ => "Request failed"
            },
            Detail = result.ErrorMessage,
            Instance = HttpContext.Request.Path
        };
        problem.Extensions["errorCode"] = result.ErrorCode ?? result.ErrorKind.ToString().ToUpperInvariant();
        problem.Extensions["traceId"] = traceId;

        return StatusCode(statusCode, problem);
    }
}
