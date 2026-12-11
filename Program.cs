// File: Program.cs
using System;
using System.Diagnostics;
using System.Text;
using System.Threading.Tasks;
using Brasa.Data;
using Brasa.Data.Seed;
using Brasa.Domain.Entities;
using Brasa.Domain.Enums;
using Brasa.Infrastructure.Extensions;
using Brasa.Services;
using Brasa.Services.Common;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;

namespace Brasa;

/// <summary>
/// Application entry point composing EF Core persistence, ASP.NET Core Identity, JWT Bearer + Cookie auth,
/// authorization policies, domain services, hosted services, rate limiting, CORS, localization, compression,
/// health checks, Swagger UI, and MVC/API routing.
/// </summary>
public class Program
{
    private const string SmartAuthScheme = "BrasaSmartAuth";

    /// <summary>
    /// Configures and runs the BRASA ASP.NET Core web application.
    /// </summary>
    public static async Task Main(string[] args)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

        string connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' was not found in configuration.");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Connection string 'DefaultConnection' cannot be empty.");
        }

        // 1. Persistence (EF Core SQL Server with retry-on-failure resiliency)
        builder.Services.AddDbContext<BrasaDbContext>(options =>
            BrasaDbContext.ConfigureSqlServer(options, connectionString));

        // 2. ASP.NET Core Identity & Password/Lockout Rules
        builder.Services
            .AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = false;
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddRoles<ApplicationRole>()
            .AddRoleManager<RoleManager<ApplicationRole>>()
            .AddEntityFrameworkStores<BrasaDbContext>()
            .AddSignInManager()
            .AddDefaultTokenProviders();

        // 3. Authentication: PolicyScheme selecting JWT Bearer for /api/** and Cookie for /Admin MVC
        JwtOptions jwtOptions = builder.Configuration
            .GetSection(JwtOptions.SectionName)
            .Get<JwtOptions>() ?? new JwtOptions();

        byte[] signingKeyBytes = Encoding.UTF8.GetBytes(jwtOptions.SigningKey);
        if (signingKeyBytes.Length < 32)
        {
            throw new InvalidOperationException("Jwt:SigningKey must be at least 32 UTF-8 bytes long.");
        }

        const string defaultPlaceholderSigningKey = "replace-with-user-secrets-min-32-chars-brasa-hearth-signing-key-2026";
        if (!builder.Environment.IsDevelopment() &&
            string.Equals(jwtOptions.SigningKey, defaultPlaceholderSigningKey, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "Jwt:SigningKey must be replaced with a cryptographically random production secret outside Development.");
        }

        builder.Services
            .AddAuthentication(options =>
            {
                options.DefaultScheme = SmartAuthScheme;
                options.DefaultAuthenticateScheme = SmartAuthScheme;
                options.DefaultChallengeScheme = SmartAuthScheme;
            })
            .AddPolicyScheme(SmartAuthScheme, "Select JWT Bearer for /api and Cookie for MVC /Admin", options =>
            {
                options.ForwardDefaultSelector = context =>
                    context.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase)
                        ? JwtBearerDefaults.AuthenticationScheme
                        : CookieAuthenticationDefaults.AuthenticationScheme;
            })
            .AddCookie(CookieAuthenticationDefaults.AuthenticationScheme, options =>
            {
                options.Cookie.Name = "brasa_admin_auth";
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
                    ? CookieSecurePolicy.SameAsRequest
                    : CookieSecurePolicy.Always;
                options.LoginPath = "/Admin/Auth/Login";
                options.LogoutPath = "/Admin/Auth/Logout";
                options.AccessDeniedPath = "/Admin/Auth/Login";
                options.ExpireTimeSpan = TimeSpan.FromHours(8);
                options.SlidingExpiration = true;
                options.Events = new CookieAuthenticationEvents
                {
                    OnValidatePrincipal = async context =>
                    {
                        string? rawId = context.Principal?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                        if (!int.TryParse(rawId, out int userId) || userId <= 0)
                        {
                            context.RejectPrincipal();
                            await Microsoft.AspNetCore.Authentication.AuthenticationHttpContextExtensions.SignOutAsync(
                                context.HttpContext,
                                CookieAuthenticationDefaults.AuthenticationScheme);
                            return;
                        }

                        var db = context.HttpContext.RequestServices.GetRequiredService<BrasaDbContext>();
                        var userState = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.FirstOrDefaultAsync(
                            Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.AsNoTracking(db.Users)
                                .Where(u => u.Id == userId)
                                .Select(u => new { u.IsActive, u.LockoutEnd, u.SecurityStamp }),
                            context.HttpContext.RequestAborted);

                        if (userState is null ||
                            !userState.IsActive ||
                            (userState.LockoutEnd.HasValue && userState.LockoutEnd.Value > DateTimeOffset.UtcNow))
                        {
                            context.RejectPrincipal();
                            await Microsoft.AspNetCore.Authentication.AuthenticationHttpContextExtensions.SignOutAsync(
                                context.HttpContext,
                                CookieAuthenticationDefaults.AuthenticationScheme);
                            return;
                        }

                        string? cookieStamp = context.Principal!.FindFirst("sst")?.Value;
                        string currentStamp = Brasa.Services.Implementations.TokenService.ComputeSecurityStampFingerprint(userState.SecurityStamp);
                        if (!string.Equals(cookieStamp, currentStamp, StringComparison.Ordinal))
                        {
                            context.RejectPrincipal();
                            await Microsoft.AspNetCore.Authentication.AuthenticationHttpContextExtensions.SignOutAsync(
                                context.HttpContext,
                                CookieAuthenticationDefaults.AuthenticationScheme);
                            return;
                        }

                        var currentRoles = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.ToListAsync(
                            db.UserRoles
                                .Where(ur => ur.UserId == userId)
                                .Join(db.Roles, ur => ur.RoleId, r => r.Id, (_, r) => r.Name),
                            context.HttpContext.RequestAborted);

                        bool stillStaff = currentRoles.Any(r =>
                            string.Equals(r, UserRoleNames.Admin, StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(r, UserRoleNames.SuperAdmin, StringComparison.OrdinalIgnoreCase));

                        if (!stillStaff)
                        {
                            context.RejectPrincipal();
                            await Microsoft.AspNetCore.Authentication.AuthenticationHttpContextExtensions.SignOutAsync(
                                context.HttpContext,
                                CookieAuthenticationDefaults.AuthenticationScheme);
                        }
                    }
                };
            })
            .AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwtOptions.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwtOptions.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(signingKeyBytes),
                    RequireSignedTokens = true,
                    RequireExpirationTime = true,
                    ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero,
                    NameClaimType = "name",
                    RoleClaimType = "role"
                };
                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = async context =>
                    {
                        if (context.Principal is null)
                        {
                            context.Fail("Missing principal.");
                            return;
                        }

                        string? subValue = context.Principal.FindFirst("sub")?.Value
                            ?? context.Principal.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

                        if (!int.TryParse(subValue, out int userId) || userId <= 0)
                        {
                            context.Fail("Invalid subject claim.");
                            return;
                        }

                        var db = context.HttpContext.RequestServices.GetRequiredService<Brasa.Data.BrasaDbContext>();
                        var userState = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.FirstOrDefaultAsync(
                            Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.AsNoTracking(db.Users)
                                .Where(u => u.Id == userId)
                                .Select(u => new { u.IsActive, u.LockoutEnd, u.SecurityStamp }),
                            context.HttpContext.RequestAborted);

                        if (userState is null || !userState.IsActive)
                        {
                            context.Fail("User account is inactive.");
                            return;
                        }

                        if (userState.LockoutEnd.HasValue && userState.LockoutEnd.Value > DateTimeOffset.UtcNow)
                        {
                            context.Fail("User account is locked.");
                            return;
                        }

                        string? tokenStamp = context.Principal.FindFirst("sst")?.Value;
                        string currentStamp = Brasa.Services.Implementations.TokenService.ComputeSecurityStampFingerprint(userState.SecurityStamp);
                        if (!string.Equals(tokenStamp, currentStamp, StringComparison.Ordinal))
                        {
                            context.Fail("Session security stamp is no longer valid.");
                            return;
                        }

                        var currentRoles = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.ToListAsync(
                            db.UserRoles
                                .Where(ur => ur.UserId == userId)
                                .Join(db.Roles, ur => ur.RoleId, r => r.Id, (_, r) => r.Name),
                            context.HttpContext.RequestAborted);

                        var tokenRoles = context.Principal.Claims
                            .Where(c => string.Equals(c.Type, "role", StringComparison.OrdinalIgnoreCase)
                                     || string.Equals(c.Type, System.Security.Claims.ClaimTypes.Role, StringComparison.OrdinalIgnoreCase))
                            .Select(c => c.Value)
                            .Where(v => !string.IsNullOrWhiteSpace(v))
                            .ToList();

                        if (tokenRoles.Count == 0 ||
                            !tokenRoles.All(tr => currentRoles.Any(dbRole => string.Equals(dbRole, tr, StringComparison.OrdinalIgnoreCase))))
                        {
                            context.Fail("User role assignment has changed.");
                        }
                    },
                    OnChallenge = async context =>
                    {
                        context.HandleResponse();
                        if (context.Response.HasStarted)
                        {
                            return;
                        }

                        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                        context.Response.ContentType = "application/problem+json";

                        var problem = new ProblemDetails
                        {
                            Status = StatusCodes.Status401Unauthorized,
                            Title = "Unauthorized",
                            Detail = string.IsNullOrWhiteSpace(context.ErrorDescription)
                                ? "A valid Bearer access token is required to access this endpoint."
                                : context.ErrorDescription,
                            Instance = context.HttpContext.Request.Path
                        };
                        problem.Extensions["errorCode"] = "UNAUTHORIZED";
                        problem.Extensions["traceId"] = Activity.Current?.Id ?? context.HttpContext.TraceIdentifier;

                        await context.Response.WriteAsJsonAsync(problem);
                    },
                    OnForbidden = async context =>
                    {
                        if (context.Response.HasStarted)
                        {
                            return;
                        }

                        context.Response.StatusCode = StatusCodes.Status403Forbidden;
                        context.Response.ContentType = "application/problem+json";

                        var problem = new ProblemDetails
                        {
                            Status = StatusCodes.Status403Forbidden,
                            Title = "Forbidden",
                            Detail = "Your account role does not have permission to perform this action.",
                            Instance = context.HttpContext.Request.Path
                        };
                        problem.Extensions["errorCode"] = "FORBIDDEN";
                        problem.Extensions["traceId"] = Activity.Current?.Id ?? context.HttpContext.TraceIdentifier;

                        await context.Response.WriteAsJsonAsync(problem);
                    }
                };
            });

        // 4. Role Authorization Policies
        builder.Services.AddAuthorization(options =>
        {
            options.AddPolicy("CustomerOnly", policy =>
                policy.RequireRole(UserRoleNames.Customer));

            options.AddPolicy("AdminOnly", policy =>
                policy.RequireRole(UserRoleNames.Admin, UserRoleNames.SuperAdmin));

            options.AddPolicy("SuperAdminOnly", policy =>
                policy.RequireRole(UserRoleNames.SuperAdmin));
        });

        // 5. Hosted Startup Migrate & Seed (Development-only) + Domain Services + Web Infrastructure
        builder.Services.AddHostedService<DatabaseSeeder>();
        builder.Services.AddBrasaApplicationServices(builder.Configuration);
        builder.Services.AddBrasaWebInfrastructure(builder.Configuration);

        WebApplication app = builder.Build();

        // 6. HTTP Middleware Pipeline
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        app.UseResponseCompression();
        app.UseBrasaSwagger();

        if (!app.Environment.IsDevelopment())
        {
            app.UseHsts();
            app.UseHttpsRedirection();
            app.UseStaticFiles();
        }
        else
        {
            // Prevent Chromium/browser heuristic disk-caching of edited JS/CSS modules in Development.
            app.UseStaticFiles(new StaticFileOptions
            {
                OnPrepareResponse = ctx =>
                {
                    ctx.Context.Response.Headers.CacheControl = "no-cache, no-store, must-revalidate";
                    ctx.Context.Response.Headers.Pragma = "no-cache";
                    ctx.Context.Response.Headers.Expires = "0";
                }
            });
        }
        app.UseRouting();
        app.UseRequestLocalization();

        app.UseCors(WebApplicationBuilderExtensions.PublicCorsPolicyName);
        app.UseResponseCaching();
        app.UseRateLimiter();
        app.UseAuthentication();
        app.UseAuthorization();

        // 7. Endpoints: Health, Admin Area MVC, Public SPA MVC, and REST APIs
        app.MapHealthChecks("/health");

        app.MapControllerRoute(
            name: "areas",
            pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

        app.MapControllerRoute(
            name: "default",
            pattern: "{controller=Home}/{action=Index}/{id?}");

        app.MapControllers();

        await app.RunAsync();
    }
}
