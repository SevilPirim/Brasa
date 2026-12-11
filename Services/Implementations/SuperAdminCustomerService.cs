// File: Services/Implementations/SuperAdminCustomerService.cs
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Data;
using Brasa.Domain.Entities;
using Brasa.Domain.Enums;
using Brasa.Services.Common;
using Brasa.Services.DTOs;
using Brasa.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Brasa.Services.Implementations;

/// <summary>
/// SuperAdmin customer oversight and GDPR-compliant profile anonymization service preserving financial order records.
/// </summary>
public sealed class SuperAdminCustomerService : ISuperAdminCustomerService
{
    private readonly BrasaDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ITokenService _tokenService;
    private readonly IAuditService _auditService;

    /// <summary>
    /// Initializes a new <see cref="SuperAdminCustomerService"/>.
    /// </summary>
    public SuperAdminCustomerService(
        BrasaDbContext db,
        UserManager<ApplicationUser> userManager,
        ITokenService tokenService,
        IAuditService auditService)
    {
        _db = db;
        _userManager = userManager;
        _tokenService = tokenService;
        _auditService = auditService;
    }

    /// <inheritdoc />
    public async Task<Result<PagedResult<SuperAdminCustomerSummaryDto>>> ListCustomersAsync(
        string? search,
        bool? isActive,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        IQueryable<ApplicationUser> query =
            from u in _db.Users.AsNoTracking().Include(x => x.CustomerProfile)
            join ur in _db.UserRoles.AsNoTracking() on u.Id equals ur.UserId
            join r in _db.Roles.AsNoTracking() on ur.RoleId equals r.Id
            where r.Name == UserRoleNames.Customer
            select u;

        if (isActive.HasValue)
        {
            query = query.Where(u => u.IsActive == isActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim();
            query = query.Where(u =>
                (u.Email != null && u.Email.Contains(term)) ||
                u.FullName.Contains(term) ||
                (u.CustomerProfile != null && u.CustomerProfile.Phone != null && u.CustomerProfile.Phone.Contains(term)));
        }

        var projected = query
            .OrderByDescending(u => u.CreatedAtUtc)
            .Select(u => new SuperAdminCustomerSummaryDto(
                u.Id,
                u.Email ?? string.Empty,
                u.FullName,
                u.CustomerProfile != null ? u.CustomerProfile.Phone : u.PhoneNumber,
                u.CustomerProfile != null ? u.CustomerProfile.DefaultLanguage : u.Language,
                u.IsActive,
                u.CustomerProfile != null && u.CustomerProfile.MarketingOptIn,
                u.CreatedAtUtc,
                u.LastLoginUtc,
                _db.Reservations.Count(res => res.CustomerUserId == u.Id),
                _db.Orders.Count(o => o.CustomerUserId == u.Id),
                _db.Reviews.Count(rev => rev.CustomerUserId == u.Id)));

        PagedResult<SuperAdminCustomerSummaryDto> paged = await projected.ToPagedResultAsync(
            page,
            pageSize,
            dto => dto,
            maxPageSize: 100,
            cancellationToken: cancellationToken);

        return Result<PagedResult<SuperAdminCustomerSummaryDto>>.Success(paged);
    }

    /// <inheritdoc />
    public async Task<Result<SuperAdminCustomerDetailDto>> GetCustomerByIdAsync(
        int customerId,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ApplicationUser? user = await _db.Users
            .AsNoTracking()
            .Include(u => u.CustomerProfile)
                .ThenInclude(cp => cp!.Addresses)
            .FirstOrDefaultAsync(u => u.Id == customerId, cancellationToken);

        if (user is null)
        {
            return Result<SuperAdminCustomerDetailDto>.NotFound(
                LocalizedText.Pick($"Customer #{customerId} was not found.", $"#{customerId} müştəri tapılmadı.", language),
                "CUSTOMER_NOT_FOUND");
        }

        IList<string> roles = await _userManager.GetRolesAsync(user);
        if (!roles.Any(r => string.Equals(r, UserRoleNames.Customer, StringComparison.OrdinalIgnoreCase)))
        {
            return Result<SuperAdminCustomerDetailDto>.NotFound(
                LocalizedText.Pick($"User #{customerId} does not hold the Customer role.", $"#{customerId} istifadəçisi müştəri roluna malik deyil.", language),
                "CUSTOMER_NOT_FOUND");
        }

        int reservationsCount = await _db.Reservations
            .AsNoTracking()
            .CountAsync(r => r.CustomerUserId == customerId, cancellationToken);

        DateOnly? lastReservationDate = await _db.Reservations
            .AsNoTracking()
            .Where(r => r.CustomerUserId == customerId)
            .OrderByDescending(r => r.Date)
            .Select(r => (DateOnly?)r.Date)
            .FirstOrDefaultAsync(cancellationToken);

        var orderRows = await _db.Orders
            .AsNoTracking()
            .Where(o => o.CustomerUserId == customerId)
            .Select(o => new { o.Status, o.TotalUsd, o.TotalAzn, o.CreatedAtUtc })
            .ToListAsync(cancellationToken);

        int ordersCount = orderRows.Count;
        decimal spentUsd = orderRows.Where(o => o.Status != OrderStatus.Cancelled).Sum(o => o.TotalUsd);
        decimal spentAzn = orderRows.Where(o => o.Status != OrderStatus.Cancelled).Sum(o => o.TotalAzn);
        DateTime? lastOrderUtc = orderRows.Count > 0 ? orderRows.Max(o => o.CreatedAtUtc) : null;

        int reviewsCount = await _db.Reviews
            .AsNoTracking()
            .CountAsync(r => r.CustomerUserId == customerId, cancellationToken);

        IReadOnlyList<CustomerAddressDto> addresses = user.CustomerProfile?.Addresses
            .OrderByDescending(a => a.IsDefault)
            .ThenBy(a => a.Id)
            .Select(a => new CustomerAddressDto(
                a.Id,
                a.Label,
                a.Line1,
                a.Line2,
                a.Instructions,
                a.Latitude,
                a.Longitude,
                a.IsDefault))
            .ToList() ?? new List<CustomerAddressDto>();

        return Result<SuperAdminCustomerDetailDto>.Success(new SuperAdminCustomerDetailDto(
            user.Id,
            user.Email ?? string.Empty,
            user.FullName,
            user.CustomerProfile?.Phone ?? user.PhoneNumber,
            user.CustomerProfile?.DefaultLanguage ?? user.Language,
            user.IsActive,
            user.CustomerProfile?.MarketingOptIn ?? false,
            user.CustomerProfile?.Notes,
            user.AvatarUrl,
            user.CreatedAtUtc,
            user.LastLoginUtc,
            reservationsCount,
            ordersCount,
            reviewsCount,
            spentUsd,
            spentAzn,
            lastOrderUtc,
            lastReservationDate,
            addresses));
    }

    /// <inheritdoc />
    public async Task<Result<SuperAdminCustomerSummaryDto>> SetCustomerActiveAsync(
        int customerId,
        SetAccountActiveRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        ApplicationUser? user = await _db.Users
            .Include(u => u.CustomerProfile)
            .FirstOrDefaultAsync(u => u.Id == customerId, cancellationToken);

        if (user is null)
        {
            return Result<SuperAdminCustomerSummaryDto>.NotFound(
                LocalizedText.Pick($"Customer #{customerId} was not found.", $"#{customerId} müştəri tapılmadı.", language),
                "CUSTOMER_NOT_FOUND");
        }

        IList<string> roles = await _userManager.GetRolesAsync(user);
        if (!roles.Any(r => string.Equals(r, UserRoleNames.Customer, StringComparison.OrdinalIgnoreCase)) ||
            roles.Any(r => string.Equals(r, UserRoleNames.SuperAdmin, StringComparison.OrdinalIgnoreCase) ||
                           string.Equals(r, UserRoleNames.Admin, StringComparison.OrdinalIgnoreCase)))
        {
            return Result<SuperAdminCustomerSummaryDto>.ValidationFailure(
                "id",
                LocalizedText.Pick(
                    "Target account is not a non-staff Customer account.",
                    "Hədəf hesab müştəri hesabı deyil.",
                    language),
                "NOT_A_CUSTOMER_ACCOUNT");
        }

        user.IsActive = request.IsActive;
        if (request.IsActive)
        {
            user.LockoutEnd = null;
            user.AccessFailedCount = 0;
        }

        await _userManager.UpdateAsync(user);

        int revoked = 0;
        if (!request.IsActive)
        {
            await _userManager.UpdateSecurityStampAsync(user);
            revoked = await _tokenService.RevokeAllRefreshTokensAsync(user.Id, cancellationToken);
        }

        await _auditService.LogAsync(
            request.IsActive ? "SuperAdminEnabledCustomer" : "SuperAdminDisabledCustomer",
            nameof(ApplicationUser),
            user.Id.ToString(),
            new { user.IsActive, request.Reason, refreshTokensRevoked = revoked },
            saveChanges: true,
            cancellationToken);

        int reservationsCount = await _db.Reservations.CountAsync(r => r.CustomerUserId == user.Id, cancellationToken);
        int ordersCount = await _db.Orders.CountAsync(o => o.CustomerUserId == user.Id, cancellationToken);
        int reviewsCount = await _db.Reviews.CountAsync(r => r.CustomerUserId == user.Id, cancellationToken);

        return Result<SuperAdminCustomerSummaryDto>.Success(new SuperAdminCustomerSummaryDto(
            user.Id,
            user.Email ?? string.Empty,
            user.FullName,
            user.CustomerProfile?.Phone ?? user.PhoneNumber,
            user.CustomerProfile?.DefaultLanguage ?? user.Language,
            user.IsActive,
            user.CustomerProfile?.MarketingOptIn ?? false,
            user.CreatedAtUtc,
            user.LastLoginUtc,
            reservationsCount,
            ordersCount,
            reviewsCount));
    }

    /// <inheritdoc />
    public async Task<Result<CustomerGdprAnonymizeResponse>> AnonymizeCustomerAsync(
        int customerId,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ApplicationUser? user = await _db.Users
            .Include(u => u.CustomerProfile)
                .ThenInclude(cp => cp!.Addresses)
            .FirstOrDefaultAsync(u => u.Id == customerId, cancellationToken);

        if (user is null)
        {
            return Result<CustomerGdprAnonymizeResponse>.NotFound(
                LocalizedText.Pick($"Customer #{customerId} was not found.", $"#{customerId} müştəri tapılmadı.", language),
                "CUSTOMER_NOT_FOUND");
        }

        IList<string> roles = await _userManager.GetRolesAsync(user);
        if (!roles.Any(r => string.Equals(r, UserRoleNames.Customer, StringComparison.OrdinalIgnoreCase)) ||
            roles.Any(r => string.Equals(r, UserRoleNames.SuperAdmin, StringComparison.OrdinalIgnoreCase) ||
                           string.Equals(r, UserRoleNames.Admin, StringComparison.OrdinalIgnoreCase)))
        {
            return Result<CustomerGdprAnonymizeResponse>.ValidationFailure(
                "id",
                LocalizedText.Pick(
                    "GDPR customer erasure applies strictly to non-staff Customer accounts.",
                    "GDPR məlumat anonimləşdirilməsi yalnız müştəri hesablarına tətbiq olunur.",
                    language),
                "NOT_A_CUSTOMER_ACCOUNT");
        }

        string anonEmail = $"deleted-user-{user.Id}@anonymized.local";

        IExecutionStrategy strategy = _db.Database.CreateExecutionStrategy();
        CustomerGdprAnonymizeResponse response = await strategy.ExecuteAsync(async () =>
        {
            await using IDbContextTransaction tx = await _db.Database.BeginTransactionAsync(cancellationToken);

            user.IsActive = false;
            user.FullName = $"Deleted Guest #{user.Id}";
            user.Email = anonEmail;
            user.NormalizedEmail = anonEmail.ToUpperInvariant();
            user.UserName = anonEmail;
            user.NormalizedUserName = anonEmail.ToUpperInvariant();
            user.EmailConfirmed = false;
            user.PhoneNumber = null;
            user.PhoneNumberConfirmed = false;
            user.AvatarUrl = null;
            user.PasswordHash = null;
            user.LockoutEnabled = true;
            user.LockoutEnd = DateTimeOffset.MaxValue;
            user.SecurityStamp = Guid.NewGuid().ToString("N");

            int addressesRemoved = 0;
            if (user.CustomerProfile is not null)
            {
                user.CustomerProfile.Phone = null;
                user.CustomerProfile.Notes = null;
                user.CustomerProfile.MarketingOptIn = false;

                addressesRemoved = user.CustomerProfile.Addresses.Count;
                if (addressesRemoved > 0)
                {
                    _db.CustomerAddresses.RemoveRange(user.CustomerProfile.Addresses);
                }
            }

            List<Cart> activeCarts = await _db.Carts
                .Where(c => c.CustomerUserId == user.Id && c.Status == CartStatus.Active)
                .ToListAsync(cancellationToken);

            if (activeCarts.Count > 0)
            {
                _db.Carts.RemoveRange(activeCarts);
            }

            await _db.SaveChangesAsync(cancellationToken);

            int tokensRevoked = await _tokenService.RevokeAllRefreshTokensAsync(user.Id, cancellationToken);
            int ordersRetained = await _db.Orders.CountAsync(o => o.CustomerUserId == user.Id, cancellationToken);

            await _auditService.LogAsync(
                "SuperAdminCustomerGdprAnonymized",
                nameof(ApplicationUser),
                user.Id.ToString(),
                new
                {
                    anonymizedEmail = anonEmail,
                    addressesRemoved,
                    refreshTokensRevoked = tokensRevoked,
                    ordersRetained
                },
                saveChanges: true,
                cancellationToken);

            await tx.CommitAsync(cancellationToken);

            return new CustomerGdprAnonymizeResponse(
                user.Id,
                anonEmail,
                user.IsActive,
                addressesRemoved,
                tokensRevoked,
                ordersRetained);
        });

        return Result<CustomerGdprAnonymizeResponse>.Success(response);
    }
}
