// File: Services/ServiceCollectionExtensions.cs
using System;
using Brasa.Areas.Admin.Services;
using Brasa.Services.Background;
using Brasa.Services.Common;
using Brasa.Services.DTOs;
using Brasa.Services.Implementations;
using Brasa.Services.Interfaces;
using Brasa.Services.Validators;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Brasa.Services;

/// <summary>
/// Dependency injection registration extensions for BRASA application services, validators, and background workers.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers all BRASA application services, validators, configuration bindings, and hosted workers.
    /// </summary>
    public static IServiceCollection AddBrasaApplicationServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.TryAddSingleton(TimeProvider.System);
        services.AddMemoryCache();
        services.AddHttpContextAccessor();

        services.Configure<OrderSimulationOptions>(
            configuration.GetSection(OrderSimulationOptions.SectionName));

        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddScoped<AppSettingsReader>();
        services.AddScoped<ICurrentUser, CurrentUserService>();
        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<ICartMergeService, CartMergeService>();
        services.AddScoped<IAuthService, AuthService>();

        // Validators
        services.AddScoped<IRequestValidator<CreateReservationRequest>, CreateReservationRequestValidator>();
        services.AddScoped<IRequestValidator<CancelReservationRequest>, CancelReservationRequestValidator>();
        services.AddScoped<IRequestValidator<OrderQuoteRequest>, OrderQuoteRequestValidator>();
        services.AddScoped<IRequestValidator<CreateOrderRequest>, CreateOrderRequestValidator>();
        services.AddScoped<IRequestValidator<SubmitReviewRequest>, SubmitReviewRequestValidator>();
        services.AddScoped<IRequestValidator<SubmitContactRequest>, SubmitContactRequestValidator>();
        services.AddScoped<IRequestValidator<SubscribeNewsletterRequest>, SubscribeNewsletterRequestValidator>();
        services.AddScoped<IRequestValidator<SaveMenuCategoryApiRequest>, SaveMenuCategoryApiRequestValidator>();
        services.AddScoped<IRequestValidator<SaveMenuItemApiRequest>, SaveMenuItemApiRequestValidator>();
        services.AddScoped<IRequestValidator<BulkReviewModerationRequest>, BulkReviewModerationRequestValidator>();
        services.AddScoped<IRequestValidator<RestaurantInfoApiModel>, UpdateRestaurantInfoApiValidator>();
        services.AddScoped<IRequestValidator<UpdateAboutSectionApiRequest>, UpdateAboutSectionApiValidator>();
        services.AddScoped<IRequestValidator<CreateAdminUserRequest>, CreateAdminUserRequestValidator>();
        services.AddScoped<IRequestValidator<ResetAdminPasswordRequest>, ResetAdminPasswordRequestValidator>();
        services.AddScoped<IRequestValidator<SearchRequest>, SearchRequestValidator>();

        // Domain & Application Services
        services.AddScoped<ILocalizationService, LocalizationService>();
        services.AddScoped<IMenuService, MenuService>();
        services.AddScoped<ISearchService, SearchService>();
        services.AddScoped<IReservationService, ReservationService>();
        services.AddScoped<IPricingService, PricingService>();
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<ICartService, CartService>();
        services.AddScoped<ICustomerProfileService, CustomerProfileService>();
        services.AddScoped<IMyReservationsService, MyReservationsService>();
        services.AddScoped<IMyOrdersService, MyOrdersService>();
        services.AddScoped<IMyReviewsService, MyReviewsService>();
        services.AddScoped<IReviewReplyService, ReviewReplyService>();
        services.AddScoped<IReviewService, ReviewService>();
        services.AddScoped<IContactService, ContactService>();
        services.AddScoped<INewsletterService, NewsletterService>();
        services.AddScoped<IAboutService, AboutService>();
        services.AddScoped<IRestaurantInfoService, RestaurantInfoService>();
        services.AddScoped<IGiftCardService, GiftCardService>();

        // Admin API services
        services.AddScoped<IAdminDashboardApiService, AdminDashboardApiService>();
        services.AddScoped<IAdminReservationsApiService, AdminReservationsApiService>();
        services.AddScoped<IAdminOrdersApiService, AdminOrdersApiService>();
        services.AddScoped<IAdminReviewsApiService, AdminReviewsApiService>();
        services.AddScoped<IAdminInboxAndNewsletterApiService, AdminInboxAndNewsletterApiService>();
        services.AddScoped<IAdminMenuApiService, AdminMenuApiService>();
        services.AddScoped<IAdminContentAndConfigApiService, AdminContentAndConfigApiService>();

        // SuperAdmin API services
        services.AddScoped<ISuperAdminAdminService, SuperAdminAdminService>();
        services.AddScoped<ISuperAdminCustomerService, SuperAdminCustomerService>();
        services.AddScoped<ISuperAdminAuditLogService, SuperAdminAuditLogService>();
        services.AddScoped<ISuperAdminSystemService, SuperAdminSystemService>();
        services.AddScoped<ISuperAdminStatsService, SuperAdminStatsService>();

        // Admin area services
        services.AddScoped<IAdminAuthService, AdminAuthService>();
        services.AddScoped<IAdminDashboardService, AdminDashboardService>();
        services.AddScoped<IAdminMenuService, AdminMenuService>();
        services.AddScoped<IAdminAboutService, AdminAboutService>();
        services.AddScoped<IAdminReservationService, AdminReservationService>();
        services.AddScoped<IAdminOrderService, AdminOrderService>();
        services.AddScoped<IAdminCommunityAndConfigService, AdminCommunityAndConfigService>();

        // Hosted background workers
        services.AddHostedService<OrderProgressionService>();

        return services;
    }
}
