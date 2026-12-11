// File: Infrastructure/Extensions/SwaggerExtensions.cs
using System;
using System.IO;
using System.Reflection;
using Brasa.Infrastructure.Swagger;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerUI;

namespace Brasa.Infrastructure.Extensions;

/// <summary>
/// Registers and configures multi-group OpenAPI generation and custom dark-warm BRASA Swagger UI.
/// </summary>
public static class SwaggerExtensions
{
    private const string ApiTitle = "BRASA API";

    private const string ApiDescription = """
        Bilingual (**EN / AZ**) and dual-currency (**USD $ / AZN ₼**) REST backend for BRASA Open-Fire Steakhouse.

        Use `?lang=en` or `?lang=az` (or `Accept-Language`) to switch localized text and currency.
        Anonymous cart sessions accept an `X-Cart-Token` GUID header and automatically merge upon login/registration.

        ### Development Demo Accounts
        | Role | Email | Password | Permissions |
        | :--- | :--- | :--- | :--- |
        | **SuperAdmin** | `superadmin@brasa.test` | `SuperAdmin#2025` | Full platform, role safety, audit export, system maintenance |
        | **Admin** | `admin@brasa.test` | `Admin#2025` | Reservations, kitchen orders, moderation, menu &amp; content CMS |
        | **Customer** | `aysel@brasa.test` | `Customer#2025` | Saved addresses, bookings, orders, reorder, reviews &amp; replies |
        | **Customer** | `murad@brasa.test` | `Customer#2025` | Secondary customer account for review/reply workflows |
        """;

    /// <summary>
    /// Adds grouped OpenAPI documents (<c>Public</c>, <c>Auth</c>, <c>Customer</c>, <c>Admin</c>, <c>SuperAdmin</c>, plus <c>v1</c>),
    /// JWT Bearer authentication, XML docs, language/cart filters, and realistic bilingual DTO examples.
    /// </summary>
    public static IServiceCollection AddBrasaSwagger(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.EnableAnnotations();

            options.SwaggerDoc("Public", new OpenApiInfo { Title = ApiTitle, Version = "v1 — Public", Description = ApiDescription });
            options.SwaggerDoc("Auth", new OpenApiInfo { Title = ApiTitle, Version = "v1 — Auth", Description = ApiDescription });
            options.SwaggerDoc("Customer", new OpenApiInfo { Title = ApiTitle, Version = "v1 — Customer", Description = ApiDescription });
            options.SwaggerDoc("Admin", new OpenApiInfo { Title = ApiTitle, Version = "v1 — Admin", Description = ApiDescription });
            options.SwaggerDoc("SuperAdmin", new OpenApiInfo { Title = ApiTitle, Version = "v1 — SuperAdmin", Description = ApiDescription });
            options.SwaggerDoc("v1", new OpenApiInfo { Title = ApiTitle, Version = "v1 — All Groups", Description = ApiDescription });

            options.DocInclusionPredicate((docName, apiDesc) =>
            {
                string path = apiDesc.RelativePath ?? string.Empty;
                if (!path.StartsWith("api", StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }

                if (string.Equals(docName, "v1", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }

                string group = apiDesc.GroupName ?? "Public";
                return string.Equals(group, docName, StringComparison.OrdinalIgnoreCase);
            });

            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Description = "Paste your JWT accessToken obtained from POST /api/auth/login or POST /api/auth/register."
            });

            options.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                [new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference
                    {
                        Type = ReferenceType.SecurityScheme,
                        Id = "Bearer"
                    }
                }] = Array.Empty<string>()
            });

            options.OperationFilter<AuthorizeOperationFilter>();
            options.OperationFilter<LangParameterFilter>();
            options.OperationFilter<CartTokenHeaderFilter>();
            options.OperationFilter<SearchParameterExamplesFilter>();

            string xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
            string xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
            if (File.Exists(xmlPath))
            {
                options.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);
                options.SchemaFilter<BrasaRequestExampleSchemaFilter>(xmlPath);
            }
        });

        return services;
    }

    /// <summary>
    /// Enables Swagger OpenAPI JSON and custom dark-warm BRASA Swagger UI when enabled by <c>Swagger:Enabled</c> or Development.
    /// </summary>
    public static WebApplication UseBrasaSwagger(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        bool enabled = app.Configuration.GetValue<bool?>("Swagger:Enabled") ?? app.Environment.IsDevelopment();
        if (!enabled)
        {
            return app;
        }

        app.UseSwagger();
        app.UseSwaggerUI(options =>
        {
            options.DocumentTitle = "BRASA API · Open-Fire Swagger UI";
            options.RoutePrefix = "swagger";

            options.SwaggerEndpoint("/swagger/Public/swagger.json", "Public");
            options.SwaggerEndpoint("/swagger/Auth/swagger.json", "Auth");
            options.SwaggerEndpoint("/swagger/Customer/swagger.json", "Customer");
            options.SwaggerEndpoint("/swagger/Admin/swagger.json", "Admin");
            options.SwaggerEndpoint("/swagger/SuperAdmin/swagger.json", "SuperAdmin");
            options.SwaggerEndpoint("/swagger/v1/swagger.json", "All Endpoints (v1)");

            options.EnablePersistAuthorization();
            options.DisplayRequestDuration();
            options.DocExpansion(DocExpansion.None);
            options.EnableFilter();
            options.EnableTryItOutByDefault();
            options.ConfigObject.AdditionalItems["tagsSorter"] = "alpha";
            options.ConfigObject.AdditionalItems["operationsSorter"] = "method";

            options.HeadContent = "<link rel=\"icon\" type=\"image/svg+xml\" href=\"/swagger-ui/favicon.svg\" />";
            options.InjectStylesheet("/swagger-ui/brasa.css");
        });

        return app;
    }
}
