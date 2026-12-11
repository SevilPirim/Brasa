// File: Infrastructure/Extensions/WebApplicationBuilderExtensions.cs
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO.Compression;
using System.Linq;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Brasa.Infrastructure.Errors;
using Brasa.Infrastructure.Filters;
using Brasa.Infrastructure.Health;
using Brasa.Infrastructure.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Brasa.Infrastructure.Extensions;

/// <summary>
/// Configures BRASA Web API cross-cutting concerns: ProblemDetails, JSON serialization,
/// response compression, localization, validation filters, rate limiting, CORS, health checks, and Swagger/OpenAPI.
/// </summary>
public static class WebApplicationBuilderExtensions
{
    /// <summary>CORS policy name applied to public API endpoints.</summary>
    public const string PublicCorsPolicyName = "BrasaPublicCors";

    /// <summary>Rate-limiting policy guarding authentication endpoints (<c>/api/auth/register|login|refresh</c>).</summary>
    public const string AuthRateLimitPolicy = "AuthPolicy";

    /// <summary>Rate-limiting policy for general public POST API calls.</summary>
    public const string PublicPostRateLimitPolicy = "PublicPostPolicy";

    /// <summary>Rate-limiting policy for public GET search &amp; suggest API calls (60/min).</summary>
    public const string PublicGetRateLimitPolicy = "public-get";

    /// <summary>Stricter rate-limiting policy for public review/contact/newsletter form submissions.</summary>
    public const string FormSubmitRateLimitPolicy = "FormSubmitPolicy";

    /// <summary>Rate-limiting policy guarding cart checkout submissions against bursts.</summary>
    public const string CheckoutRateLimitPolicy = "CheckoutPolicy";

    /// <summary>
    /// Registers MVC + Web API controllers, ProblemDetails, localization, response compression,
    /// health checks, CORS, rate limiters, and Swagger services.
    /// </summary>
    public static IServiceCollection AddBrasaWebInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddProblemDetails(options =>
        {
            options.CustomizeProblemDetails = ctx =>
            {
                ctx.ProblemDetails.Extensions["traceId"] =
                    Activity.Current?.Id ?? ctx.HttpContext.TraceIdentifier;
            };
        });

        services.AddExceptionHandler<BrasaExceptionHandler>();
        services.AddScoped<ModelStateValidationFilter>();

        services.AddControllersWithViews()
            .AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
                options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
                options.JsonSerializerOptions.Converters.Add(new FlexibleTimeSpanJsonConverter());
            });

        services.Configure<ApiBehaviorOptions>(options =>
        {
            // Handled consistently by ModelStateValidationFilter so every validation error shares one envelope.
            options.SuppressModelStateInvalidFilter = true;
        });

        ConfigureLocalization(services);
        ConfigureCompression(services);
        services.AddResponseCaching();
        ConfigureAntiforgery(services);
        ConfigureCors(services, configuration);
        ConfigureRateLimiting(services, configuration);
        services.AddHealthChecks().AddCheck<BrasaDatabaseHealthCheck>("database");
        services.AddBrasaSwagger(configuration);

        return services;
    }

    private static void ConfigureLocalization(IServiceCollection services)
    {
        services.Configure<RequestLocalizationOptions>(options =>
        {
            // Keep invariant-dot culture ("en-US") for numeric parsing across AZ/EN requests,
            // while switching UI culture between "en" and "az" from ?lang=, cookie, or Accept-Language.
            CultureInfo defaultCulture = CultureInfo.GetCultureInfo("en-US");
            CultureInfo[] uiCultures =
            {
                CultureInfo.GetCultureInfo("en"),
                CultureInfo.GetCultureInfo("az")
            };

            options.DefaultRequestCulture = new RequestCulture(defaultCulture, uiCultures[0]);
            options.SupportedCultures = new List<CultureInfo> { defaultCulture };
            options.SupportedUICultures = uiCultures;
            options.RequestCultureProviders = new List<IRequestCultureProvider>
            {
                new QueryStringRequestCultureProvider { QueryStringKey = "lang", UIQueryStringKey = "lang" },
                new CookieRequestCultureProvider { CookieName = "brasa_lang" },
                new AcceptLanguageHeaderRequestCultureProvider()
            };
        });
    }

    private static void ConfigureCompression(IServiceCollection services)
    {
        services.AddResponseCompression(options =>
        {
            options.EnableForHttps = true;
            options.Providers.Add<BrotliCompressionProvider>();
            options.Providers.Add<GzipCompressionProvider>();
            options.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(new[]
            {
                "application/json",
                "application/problem+json",
                "image/svg+xml"
            });
        });

        services.Configure<BrotliCompressionProviderOptions>(o => o.Level = CompressionLevel.Fastest);
        services.Configure<GzipCompressionProviderOptions>(o => o.Level = CompressionLevel.Fastest);
    }

    private static void ConfigureAntiforgery(IServiceCollection services)
    {
        services.AddAntiforgery(options =>
        {
            options.Cookie.Name = "brasa_antiforgery";
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        });
    }

    private static void ConfigureCors(IServiceCollection services, IConfiguration configuration)
    {
        string[] configuredOrigins = configuration
            .GetSection("Cors:AllowedOrigins")
            .Get<string[]>() ?? Array.Empty<string>();

        services.AddCors(options =>
        {
            options.AddPolicy(PublicCorsPolicyName, policy =>
            {
                if (configuredOrigins.Length > 0)
                {
                    policy.WithOrigins(configuredOrigins)
                          .AllowAnyHeader()
                          .AllowAnyMethod()
                          .WithExposedHeaders("X-Cart-Token");
                }
                else
                {
                    policy.AllowAnyOrigin()
                          .AllowAnyHeader()
                          .AllowAnyMethod()
                          .WithExposedHeaders("X-Cart-Token");
                }
            });
        });
    }

    private static void ConfigureRateLimiting(IServiceCollection services, IConfiguration configuration)
    {
        int authPermit = Math.Max(5, configuration.GetValue<int?>("RateLimiting:AuthPermitPerMinute") ?? 25);
        int publicPostPermit = Math.Max(5, configuration.GetValue<int?>("RateLimiting:PublicPostPermitPerMinute") ?? 30);
        int publicGetPermit = Math.Max(10, configuration.GetValue<int?>("RateLimiting:PublicGetPermitPerMinute") ?? 60);
        int formSubmitPermit = Math.Max(3, configuration.GetValue<int?>("RateLimiting:FormSubmitPermitPerMinute") ?? 8);
        int checkoutPermit = Math.Max(3, configuration.GetValue<int?>("RateLimiting:CheckoutPermitPerMinute") ?? 10);

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (context, cancellationToken) =>
            {
                HttpContext httpContext = context.HttpContext;
                httpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;

                var problem = new ProblemDetails
                {
                    Status = StatusCodes.Status429TooManyRequests,
                    Title = "Too many requests",
                    Detail = "Rate limit exceeded. Please wait briefly before submitting again.",
                    Instance = httpContext.Request.Path
                };
                problem.Extensions["errorCode"] = "RATE_LIMIT_EXCEEDED";
                problem.Extensions["traceId"] = Activity.Current?.Id ?? httpContext.TraceIdentifier;

                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out TimeSpan retryAfter))
                {
                    httpContext.Response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString();
                }

                await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
            };

            options.AddPolicy(AuthRateLimitPolicy, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: ResolveClientPartitionKey(httpContext),
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = authPermit,
                        Window = TimeSpan.FromMinutes(1),
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                        QueueLimit = 0
                    }));

            options.AddPolicy(PublicPostRateLimitPolicy, httpContext =>
                RateLimitPartition.GetSlidingWindowLimiter(
                    partitionKey: ResolveClientPartitionKey(httpContext),
                    factory: _ => new SlidingWindowRateLimiterOptions
                    {
                        PermitLimit = publicPostPermit,
                        Window = TimeSpan.FromMinutes(1),
                        SegmentsPerWindow = 4,
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                        QueueLimit = 0
                    }));

            options.AddPolicy(FormSubmitRateLimitPolicy, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: ResolveClientPartitionKey(httpContext),
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = formSubmitPermit,
                        Window = TimeSpan.FromMinutes(1),
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                        QueueLimit = 0
                    }));

            options.AddPolicy(CheckoutRateLimitPolicy, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: ResolveClientPartitionKey(httpContext),
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = checkoutPermit,
                        Window = TimeSpan.FromMinutes(1),
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                        QueueLimit = 0
                    }));

            options.AddPolicy(PublicGetRateLimitPolicy, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: ResolveClientPartitionKey(httpContext),
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = publicGetPermit,
                        Window = TimeSpan.FromMinutes(1),
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                        QueueLimit = 0
                    }));
        });
    }

    private static string ResolveClientPartitionKey(HttpContext context) =>
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
}
