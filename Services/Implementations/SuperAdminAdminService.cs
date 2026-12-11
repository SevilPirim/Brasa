// File: Services/Implementations/SuperAdminAdminService.cs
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
/// SuperAdmin service managing staff administrator accounts, role transitions,
/// active status &amp; token revocation, password resets, and soft-deletion/anonymization.
/// </summary>
public sealed class SuperAdminAdminService : ISuperAdminAdminService
{
    private readonly BrasaDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ITokenService _tokenService;
    private readonly IRequestValidator<CreateAdminUserRequest> _createValidator;
    private readonly IRequestValidator<ResetAdminPasswordRequest> _resetPasswordValidator;
    private readonly IAuditService _auditService;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new <see cref="SuperAdminAdminService"/>.
    /// </summary>
    public SuperAdminAdminService(
        BrasaDbContext db,
        UserManager<ApplicationUser> userManager,
        ITokenService tokenService,
        IRequestValidator<CreateAdminUserRequest> createValidator,
        IRequestValidator<ResetAdminPasswordRequest> resetPasswordValidator,
        IAuditService auditService,
        TimeProvider timeProvider)
    {
        _db = db;
        _userManager = userManager;
        _tokenService = tokenService;
        _createValidator = createValidator;
        _resetPasswordValidator = resetPasswordValidator;
        _auditService = auditService;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<SuperAdminUserDto>>> GetAdminsAsync(
        CancellationToken cancellationToken = default)
    {
        DateTime utcNow = _timeProvider.GetUtcNow().UtcDateTime;

        var adminRows = await (
            from ur in _db.UserRoles.AsNoTracking()
            join r in _db.Roles.AsNoTracking() on ur.RoleId equals r.Id
            join u in _db.Users.AsNoTracking() on ur.UserId equals u.Id
            where r.Name == UserRoleNames.SuperAdmin || r.Name == UserRoleNames.Admin
            select new
            {
                u.Id,
                Email = u.Email ?? string.Empty,
                u.FullName,
                Role = r.Name ?? UserRoleNames.Admin,
                u.IsActive,
                u.CreatedAtUtc,
                u.LastLoginUtc,
                ActiveRefreshTokenCount = _db.RefreshTokens.Count(
                    rt => rt.UserId == u.Id && rt.RevokedUtc == null && rt.ExpiresUtc > utcNow)
            })
            .ToListAsync(cancellationToken);

        List<SuperAdminUserDto> dtos = adminRows
            .GroupBy(x => x.Id)
            .Select(g =>
            {
                var top = g.OrderByDescending(x => x.Role == UserRoleNames.SuperAdmin).First();
                return new SuperAdminUserDto(
                    top.Id,
                    top.Email,
                    top.FullName,
                    top.Role,
                    top.IsActive,
                    top.CreatedAtUtc,
                    top.LastLoginUtc,
                    top.ActiveRefreshTokenCount);
            })
            .OrderByDescending(d => d.Role == UserRoleNames.SuperAdmin)
            .ThenByDescending(d => d.IsActive)
            .ThenBy(d => d.FullName)
            .ToList();

        return Result<IReadOnlyList<SuperAdminUserDto>>.Success(dtos);
    }

    /// <inheritdoc />
    public async Task<Result<SuperAdminUserDto>> CreateAdminAsync(
        int actorUserId,
        CreateAdminUserRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        ValidationSummary validation = await _createValidator.ValidateAsync(request, language, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<SuperAdminUserDto>.ValidationFailure(validation.ToDictionary(), validation.GetSummaryMessage(language));
        }

        Result<string> roleCheck = SuperAdminRoleSafetyRules.ValidateCreateAdminRole(request.Role, language);
        if (!roleCheck.IsSuccess)
        {
            return Result<SuperAdminUserDto>.ValidationFailure(roleCheck.ValidationErrors!, roleCheck.ErrorMessage ?? "Invalid admin role.");
        }

        string email = request.Email.Trim();
        ApplicationUser? existing = await _userManager.FindByEmailAsync(email);
        if (existing is not null)
        {
            return Result<SuperAdminUserDto>.Conflict(
                LocalizedText.Pick(
                    $"An account with email '{email}' already exists.",
                    $"'{email}' e-poçt ünvanı ilə hesab artıq mövcuddur.",
                    language),
                "EMAIL_ALREADY_EXISTS");
        }

        DateTime utcNow = _timeProvider.GetUtcNow().UtcDateTime;
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = request.FullName.Trim(),
            Language = request.Language,
            IsActive = true,
            EmailConfirmed = true,
            CreatedAtUtc = utcNow
        };

        IExecutionStrategy strategy = _db.Database.CreateExecutionStrategy();
        Result<SuperAdminUserDto> createdResult = await strategy.ExecuteAsync(async () =>
        {
            await using IDbContextTransaction tx = await _db.Database.BeginTransactionAsync(cancellationToken);

            IdentityResult createRes = await _userManager.CreateAsync(user, request.TemporaryPassword);
            if (!createRes.Succeeded)
            {
                return MapIdentityFailure<SuperAdminUserDto>(createRes, language);
            }

            IdentityResult roleRes = await _userManager.AddToRoleAsync(user, roleCheck.Value!);
            if (!roleRes.Succeeded)
            {
                return MapIdentityFailure<SuperAdminUserDto>(roleRes, language);
            }

            await _auditService.LogAsync(
                "SuperAdminCreatedAdmin",
                nameof(ApplicationUser),
                user.Id.ToString(),
                new { actorUserId, user.Email, user.FullName, role = roleCheck.Value },
                saveChanges: true,
                cancellationToken);

            await tx.CommitAsync(cancellationToken);

            return Result<SuperAdminUserDto>.Success(new SuperAdminUserDto(
                user.Id,
                user.Email!,
                user.FullName,
                roleCheck.Value!,
                user.IsActive,
                user.CreatedAtUtc,
                user.LastLoginUtc,
                ActiveRefreshTokenCount: 0));
        });

        return createdResult;
    }

    /// <inheritdoc />
    public async Task<Result<SuperAdminUserDto>> ChangeRoleAsync(
        int actorUserId,
        int targetUserId,
        ChangeUserRoleRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        ApplicationUser? target = await _db.Users
            .FirstOrDefaultAsync(u => u.Id == targetUserId, cancellationToken);

        if (target is null)
        {
            return Result<SuperAdminUserDto>.NotFound(
                LocalizedText.Pick($"User #{targetUserId} was not found.", $"#{targetUserId} istifadəçi tapılmadı.", language),
                "USER_NOT_FOUND");
        }

        IList<string> currentRoles = await _userManager.GetRolesAsync(target);
        string primaryRole = ResolvePrimaryRole(currentRoles);
        int activeSuperAdminCount = await CountActiveSuperAdminsAsync(cancellationToken);

        Result<string> safety = SuperAdminRoleSafetyRules.ValidateRoleChange(
            actorUserId,
            target.Id,
            primaryRole,
            request.Role,
            activeSuperAdminCount,
            language);

        if (!safety.IsSuccess)
        {
            return PropagateFailure<SuperAdminUserDto>(safety);
        }

        string newRole = safety.Value!;
        if (string.Equals(primaryRole, newRole, StringComparison.OrdinalIgnoreCase) && currentRoles.Count == 1)
        {
            int tokenCount = await CountActiveRefreshTokensAsync(target.Id, cancellationToken);
            return Result<SuperAdminUserDto>.Success(MapUserDto(target, primaryRole, tokenCount));
        }

        IExecutionStrategy strategy = _db.Database.CreateExecutionStrategy();
        Result<SuperAdminUserDto> changeResult = await strategy.ExecuteAsync(async () =>
        {
            await using IDbContextTransaction tx = await _db.Database.BeginTransactionAsync(cancellationToken);

            if (currentRoles.Count > 0)
            {
                IdentityResult remRes = await _userManager.RemoveFromRolesAsync(target, currentRoles);
                if (!remRes.Succeeded)
                {
                    return MapIdentityFailure<SuperAdminUserDto>(remRes, language);
                }
            }

            IdentityResult addRes = await _userManager.AddToRoleAsync(target, newRole);
            if (!addRes.Succeeded)
            {
                return MapIdentityFailure<SuperAdminUserDto>(addRes, language);
            }

            if (string.Equals(newRole, UserRoleNames.Customer, StringComparison.OrdinalIgnoreCase))
            {
                bool hasProfile = await _db.CustomerProfiles.AnyAsync(p => p.UserId == target.Id, cancellationToken);
                if (!hasProfile)
                {
                    _db.CustomerProfiles.Add(new CustomerProfile
                    {
                        UserId = target.Id,
                        DefaultLanguage = target.Language
                    });
                    await _db.SaveChangesAsync(cancellationToken);
                }
            }

            await _userManager.UpdateSecurityStampAsync(target);
            int revoked = await _tokenService.RevokeAllRefreshTokensAsync(target.Id, cancellationToken);

            await _auditService.LogAsync(
                "SuperAdminChangedUserRole",
                nameof(ApplicationUser),
                target.Id.ToString(),
                new { actorUserId, previousRole = primaryRole, newRole, refreshTokensRevoked = revoked },
                saveChanges: true,
                cancellationToken);

            await tx.CommitAsync(cancellationToken);

            return Result<SuperAdminUserDto>.Success(MapUserDto(target, newRole, activeRefreshTokens: 0));
        });

        return changeResult;
    }

    /// <inheritdoc />
    public async Task<Result<SuperAdminUserDto>> SetActiveAsync(
        int actorUserId,
        int targetUserId,
        SetAccountActiveRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        ApplicationUser? target = await _db.Users
            .FirstOrDefaultAsync(u => u.Id == targetUserId, cancellationToken);

        if (target is null)
        {
            return Result<SuperAdminUserDto>.NotFound(
                LocalizedText.Pick($"User #{targetUserId} was not found.", $"#{targetUserId} istifadəçi tapılmadı.", language),
                "USER_NOT_FOUND");
        }

        IList<string> roles = await _userManager.GetRolesAsync(target);
        string primaryRole = ResolvePrimaryRole(roles);
        if (!string.Equals(primaryRole, UserRoleNames.Admin, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(primaryRole, UserRoleNames.SuperAdmin, StringComparison.OrdinalIgnoreCase))
        {
            return Result<SuperAdminUserDto>.ValidationFailure(
                "id",
                LocalizedText.Pick(
                    "Target account is not an administrator; manage customers under /api/superadmin/customers.",
                    "Hədəf hesab administrator deyil; müştəriləri /api/superadmin/customers bölməsindən idarə edin.",
                    language),
                "TARGET_NOT_ADMIN");
        }

        int activeSuperAdminCount = await CountActiveSuperAdminsAsync(cancellationToken);
        Result safety = SuperAdminRoleSafetyRules.ValidateActiveStateChange(
            actorUserId,
            target.Id,
            primaryRole,
            request.IsActive,
            activeSuperAdminCount,
            language);

        if (!safety.IsSuccess)
        {
            return PropagateFailure<SuperAdminUserDto>(safety);
        }

        target.IsActive = request.IsActive;
        if (request.IsActive)
        {
            target.LockoutEnd = null;
            target.AccessFailedCount = 0;
        }

        await _userManager.UpdateAsync(target);

        int revoked = 0;
        if (!request.IsActive)
        {
            await _userManager.UpdateSecurityStampAsync(target);
            revoked = await _tokenService.RevokeAllRefreshTokensAsync(target.Id, cancellationToken);
        }

        await _auditService.LogAsync(
            request.IsActive ? "SuperAdminEnabledAdmin" : "SuperAdminDisabledAdmin",
            nameof(ApplicationUser),
            target.Id.ToString(),
            new { actorUserId, request.IsActive, request.Reason, refreshTokensRevoked = revoked },
            saveChanges: true,
            cancellationToken);

        int activeTokens = request.IsActive
            ? await CountActiveRefreshTokensAsync(target.Id, cancellationToken)
            : 0;

        return Result<SuperAdminUserDto>.Success(MapUserDto(target, primaryRole, activeTokens));
    }

    /// <inheritdoc />
    public async Task<Result> ResetPasswordAsync(
        int actorUserId,
        int targetUserId,
        ResetAdminPasswordRequest request,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        ValidationSummary validation = await _resetPasswordValidator.ValidateAsync(request, language, cancellationToken);
        if (!validation.IsValid)
        {
            return Result.ValidationFailure(validation.ToDictionary(), validation.GetSummaryMessage(language));
        }

        ApplicationUser? target = await _db.Users
            .FirstOrDefaultAsync(u => u.Id == targetUserId, cancellationToken);

        if (target is null)
        {
            return Result.NotFound(
                LocalizedText.Pick($"User #{targetUserId} was not found.", $"#{targetUserId} istifadəçi tapılmadı.", language),
                "USER_NOT_FOUND");
        }

        IList<string> roles = await _userManager.GetRolesAsync(target);
        string primaryRole = ResolvePrimaryRole(roles);
        if (!string.Equals(primaryRole, UserRoleNames.Admin, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(primaryRole, UserRoleNames.SuperAdmin, StringComparison.OrdinalIgnoreCase))
        {
            return Result.Failure(
                LocalizedText.Pick(
                    "Password reset via this endpoint applies only to Admin and SuperAdmin accounts.",
                    "Bu endpoint yalnız Admin və SuperAdmin hesablarının şifrəsini sıfırlamaq üçündür.",
                    language),
                ErrorKind.Validation,
                "TARGET_NOT_ADMIN");
        }

        // Validate against ASP.NET Identity password validators before modifying persisted hash.
        foreach (IPasswordValidator<ApplicationUser> passwordValidator in _userManager.PasswordValidators)
        {
            IdentityResult pwCheck = await passwordValidator.ValidateAsync(_userManager, target, request.NewTemporaryPassword);
            if (!pwCheck.Succeeded)
            {
                return MapIdentityFailure(pwCheck, language);
            }
        }

        IExecutionStrategy strategy = _db.Database.CreateExecutionStrategy();
        Result resetResult = await strategy.ExecuteAsync(async () =>
        {
            await using IDbContextTransaction tx = await _db.Database.BeginTransactionAsync(cancellationToken);

            if (await _userManager.HasPasswordAsync(target))
            {
                IdentityResult rem = await _userManager.RemovePasswordAsync(target);
                if (!rem.Succeeded)
                {
                    return MapIdentityFailure(rem, language);
                }
            }

            IdentityResult add = await _userManager.AddPasswordAsync(target, request.NewTemporaryPassword);
            if (!add.Succeeded)
            {
                return MapIdentityFailure(add, language);
            }

            await _userManager.UpdateSecurityStampAsync(target);
            int revoked = await _tokenService.RevokeAllRefreshTokensAsync(target.Id, cancellationToken);

            await _auditService.LogAsync(
                "SuperAdminResetAdminPassword",
                nameof(ApplicationUser),
                target.Id.ToString(),
                new { actorUserId, target.Email, refreshTokensRevoked = revoked },
                saveChanges: true,
                cancellationToken);

            await tx.CommitAsync(cancellationToken);
            return Result.Success();
        });

        return resetResult;
    }

    /// <inheritdoc />
    public async Task<Result<DeleteAdminResultDto>> SoftDeleteAdminAsync(
        int actorUserId,
        int targetUserId,
        bool anonymize,
        Language language,
        CancellationToken cancellationToken = default)
    {
        ApplicationUser? target = await _db.Users
            .FirstOrDefaultAsync(u => u.Id == targetUserId, cancellationToken);

        if (target is null)
        {
            return Result<DeleteAdminResultDto>.NotFound(
                LocalizedText.Pick($"User #{targetUserId} was not found.", $"#{targetUserId} istifadəçi tapılmadı.", language),
                "USER_NOT_FOUND");
        }

        IList<string> roles = await _userManager.GetRolesAsync(target);
        string primaryRole = ResolvePrimaryRole(roles);
        int activeSuperAdminCount = await CountActiveSuperAdminsAsync(cancellationToken);

        Result safety = SuperAdminRoleSafetyRules.ValidateSoftDeleteAdmin(
            actorUserId,
            target.Id,
            primaryRole,
            activeSuperAdminCount,
            language);

        if (!safety.IsSuccess)
        {
            return PropagateFailure<DeleteAdminResultDto>(safety);
        }

        string originalEmail = target.Email ?? string.Empty;

        IExecutionStrategy strategy = _db.Database.CreateExecutionStrategy();
        DeleteAdminResultDto dto = await strategy.ExecuteAsync(async () =>
        {
            await using IDbContextTransaction tx = await _db.Database.BeginTransactionAsync(cancellationToken);

            target.IsActive = false;
            target.LockoutEnabled = true;
            target.LockoutEnd = DateTimeOffset.MaxValue;

            if (anonymize)
            {
                string anonEmail = $"deleted-admin-{target.Id}@anonymized.local";
                target.FullName = $"Deleted Staff #{target.Id}";
                target.Email = anonEmail;
                target.NormalizedEmail = anonEmail.ToUpperInvariant();
                target.UserName = anonEmail;
                target.NormalizedUserName = anonEmail.ToUpperInvariant();
                target.EmailConfirmed = false;
                target.PhoneNumber = null;
                target.PhoneNumberConfirmed = false;
                target.AvatarUrl = null;
                target.PasswordHash = null;
            }

            await _userManager.UpdateSecurityStampAsync(target);
            await _userManager.UpdateAsync(target);
            int revoked = await _tokenService.RevokeAllRefreshTokensAsync(target.Id, cancellationToken);

            await _auditService.LogAsync(
                "SuperAdminDeletedAdmin",
                nameof(ApplicationUser),
                target.Id.ToString(),
                new { actorUserId, originalEmail, anonymized = anonymize, refreshTokensRevoked = revoked },
                saveChanges: true,
                cancellationToken);

            await tx.CommitAsync(cancellationToken);

            return new DeleteAdminResultDto(
                target.Id,
                target.Email ?? string.Empty,
                target.IsActive,
                anonymize,
                revoked);
        });

        return Result<DeleteAdminResultDto>.Success(dto);
    }

    private async Task<int> CountActiveSuperAdminsAsync(CancellationToken cancellationToken)
    {
        return await (
            from ur in _db.UserRoles.AsNoTracking()
            join r in _db.Roles.AsNoTracking() on ur.RoleId equals r.Id
            join u in _db.Users.AsNoTracking() on ur.UserId equals u.Id
            where r.Name == UserRoleNames.SuperAdmin && u.IsActive
            select u.Id)
            .Distinct()
            .CountAsync(cancellationToken);
    }

    private async Task<int> CountActiveRefreshTokensAsync(int userId, CancellationToken cancellationToken)
    {
        DateTime utcNow = _timeProvider.GetUtcNow().UtcDateTime;
        return await _db.RefreshTokens
            .AsNoTracking()
            .CountAsync(rt => rt.UserId == userId && rt.RevokedUtc == null && rt.ExpiresUtc > utcNow, cancellationToken);
    }

    private static string ResolvePrimaryRole(IList<string> roles)
    {
        if (roles.Any(r => string.Equals(r, UserRoleNames.SuperAdmin, StringComparison.OrdinalIgnoreCase)))
        {
            return UserRoleNames.SuperAdmin;
        }
        if (roles.Any(r => string.Equals(r, UserRoleNames.Admin, StringComparison.OrdinalIgnoreCase)))
        {
            return UserRoleNames.Admin;
        }
        return roles.FirstOrDefault() ?? UserRoleNames.Customer;
    }

    private static SuperAdminUserDto MapUserDto(ApplicationUser u, string role, int activeRefreshTokens) =>
        new(
            u.Id,
            u.Email ?? string.Empty,
            u.FullName,
            role,
            u.IsActive,
            u.CreatedAtUtc,
            u.LastLoginUtc,
            activeRefreshTokens);

    private static Result<T> PropagateFailure<T>(Result source) =>
        source.ValidationErrors is { Count: > 0 }
            ? Result<T>.ValidationFailure(source.ValidationErrors, source.ErrorMessage ?? "Validation error.")
            : Result<T>.Failure(source.ErrorMessage ?? "Operation blocked.", source.ErrorKind, source.ErrorCode);

    private static Result<T> PropagateFailure<T>(Result<string> source) =>
        source.ValidationErrors is { Count: > 0 }
            ? Result<T>.ValidationFailure(source.ValidationErrors, source.ErrorMessage ?? "Validation error.")
            : Result<T>.Failure(source.ErrorMessage ?? "Operation blocked.", source.ErrorKind, source.ErrorCode);

    private static Result<T> MapIdentityFailure<T>(IdentityResult identityResult, Language language)
    {
        string[] messages = identityResult.Errors.Select(e => e.Description).ToArray();
        return Result<T>.ValidationFailure(
            new Dictionary<string, string[]> { ["identity"] = messages },
            messages.Length > 0 ? messages[0] : LocalizedText.Pick("Identity validation failed.", "Identifikasiya yoxlaması uğursuz oldu.", language));
    }

    private static Result MapIdentityFailure(IdentityResult identityResult, Language language)
    {
        string[] messages = identityResult.Errors.Select(e => e.Description).ToArray();
        return Result.ValidationFailure(
            new Dictionary<string, string[]> { ["identity"] = messages },
            messages.Length > 0 ? messages[0] : LocalizedText.Pick("Identity validation failed.", "Identifikasiya yoxlaması uğursuz oldu.", language));
    }
}
