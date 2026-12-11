// File: Infrastructure/Filters/ModelStateValidationFilter.cs
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Brasa.Infrastructure.Filters;

/// <summary>
/// Action filter returning a standardized RFC 7807 <see cref="ValidationProblemDetails"/> payload
/// whenever ASP.NET Core model binding or DataAnnotations validation fails on an API controller.
/// </summary>
public sealed class ModelStateValidationFilter : IActionFilter
{
    /// <inheritdoc />
    public void OnActionExecuting(ActionExecutingContext context)
    {
        if (context.ModelState.IsValid)
        {
            return;
        }

        Dictionary<string, string[]> errors = context.ModelState
            .Where(kvp => kvp.Value is { Errors.Count: > 0 })
            .ToDictionary(
                kvp => string.IsNullOrWhiteSpace(kvp.Key) ? "request" : kvp.Key,
                kvp => kvp.Value!.Errors
                    .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Invalid value." : e.ErrorMessage)
                    .ToArray(),
                StringComparer.OrdinalIgnoreCase);

        var problemDetails = new ValidationProblemDetails(errors)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "One or more validation errors occurred.",
            Detail = errors.Values.SelectMany(v => v).FirstOrDefault() ?? "Invalid request payload.",
            Instance = context.HttpContext.Request.Path
        };

        problemDetails.Extensions["errorCode"] = "MODEL_VALIDATION_ERROR";
        problemDetails.Extensions["traceId"] = Activity.Current?.Id ?? context.HttpContext.TraceIdentifier;

        context.Result = new BadRequestObjectResult(problemDetails);
    }

    /// <inheritdoc />
    public void OnActionExecuted(ActionExecutedContext context)
    {
    }
}
