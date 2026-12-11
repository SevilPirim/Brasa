// File: Services/Implementations/AuthService.cs
using System;
using System.Collections.Generic;
using System.Globalization;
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
using Microsoft.Extensions.Logging;
using IdentitySignInResult = Microsoft.AspNetCore.Identity.SignInResult;

namespace Brasa.Services.Implementations;

/// <summary>
/// Implements Identity-backed customer registration, JWT login with lockout protection,
/// refresh token rotation, logout revocation, password management, and caller profile updates.
/// </summary>
public sealed class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly BrasaDbContext _db;
    private readonly ITokenService _tokenService;
    private readonly ICartMergeService _cartMergeService;
    private readonly IAuditService _auditService;
    private readonly ILocalizationService _localization;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<AuthService> _logger;

    /// <summary>
    /// Initializes a new <see cref="AuthService"/>.
    /// </summary>
    public AuthService(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        BrasaDbContext db,
        ITokenService tokenService,
        ICartMergeService cartMergeService,
        IAuditService auditService,
        ILocalizationService localization,
        TimeProvider timeProvider,
        ILogger<AuthService> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _db = db;
        _tokenService = tokenService;
        _cartMergeService = cartMergeService;
        _auditService = auditService;
        _localization = localization;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<Result<AuthResponse>> RegisterAsync(
        RegisterRequest request,
        Guid? guestCartToken,
        string? clientIp,
        Language fallbackLanguage,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        string email = request.Email.Trim();
        Language effectiveLanguage = request.Language ?? fallbackLanguage;
        ApplicationUser? existing = await _userManager.FindByEmailAsync(email);
        if (existing is not null)
        {
            return Result<AuthResponse>.Conflict(
                LocalizedText.Pick(
                    "An account with this email address already exists.",
                    "Bu e-poçt ünvanı ilə artıq hesab mövcuddur.",
                    effectiveLanguage),
                "EMAIL_ALREADY_EXISTS");
        }

        DateTime utcNow = _timeProvider.GetUtcNow().UtcDateTime;

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = request.FullName.Trim(),
            Language = effectiveLanguage,
            IsActive = true,
            EmailConfirmed = true,
            CreatedAtUtc = utcNow,
            LastLoginUtc = utcNow
        };

        IdentityResult createResult = await _userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            return MapIdentityErrors<AuthResponse>(createResult);
        }

        IdentityResult roleResult = await _userManager.AddToRoleAsync(user, UserRoleNames.Customer);
        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);
            return MapIdentityErrors<AuthResponse>(roleResult);
        }

        var profile = new CustomerProfile
        {
            UserId = user.Id,
            Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim(),
            DefaultLanguage = effectiveLanguage,
            MarketingOptIn = request.MarketingOptIn
        };

        _db.CustomerProfiles.Add(profile);
        await _db.SaveChangesAsync(cancellationToken);

        if (guestCartToken.HasValue)
        {
            await _cartMergeService.MergeGuestCartAsync(user.Id, guestCartToken.Value, cancellationToken);
        }

        var roles = new List<string> { UserRoleNames.Customer };
        AccessTokenResult accessToken = _tokenService.GenerateAccessToken(user, roles);
        GeneratedRefreshToken refreshToken = _tokenService.GenerateRefreshToken();
        await _tokenService.IssueRefreshTokenAsync(user.Id, refreshToken.TokenHash, clientIp, cancellationToken);

        await _auditService.LogAsync(
            userId: user.Id,
            userName: user.Email ?? user.UserName ?? email,
            role: UserRoleNames.Customer,
            action: "CustomerRegistered",
            entityName: nameof(ApplicationUser),
            entityId: user.Id.ToString(CultureInfo.InvariantCulture),
            details: new { mergedGuestCart = guestCartToken.HasValue },
            ip: clientIp,
            saveChanges: true,
            cancellationToken: cancellationToken);

        return Result<AuthResponse>.Success(
            BuildAuthResponse(user, UserRoleNames.Customer, accessToken, refreshToken.PlaintextToken));
    }

    /// <inheritdoc />
    public async Task<Result<AuthResponse>> LoginAsync(
        LoginRequest request,
        Guid? guestCartToken,
        string? clientIp,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        Language lang = _localization.GetCurrentLanguage();
        string lookup = request.Email.Trim();
        ApplicationUser? user = await _userManager.FindByEmailAsync(lookup)
            ?? await _userManager.FindByNameAsync(lookup);

        if (user is null)
        {
            return Result<AuthResponse>.Unauthorized(
                LocalizedText.Pick("Invalid email or password.", "E-poçt və ya şifrə yanlışdır.", lang),
                "INVALID_CREDENTIALS");
        }

        if (!user.IsActive)
        {
            return Result<AuthResponse>.Failure(
                LocalizedText.Pick("This account has been deactivated.", "Bu hesab deaktiv edilib.", lang),
                ErrorKind.Forbidden,
                "ACCOUNT_DISABLED");
        }

        if (await _userManager.IsLockedOutAsync(user))
        {
            return Result<AuthResponse>.Locked(
                LocalizedText.Pick(
                    "Account is temporarily locked due to multiple failed login attempts.",
                    "Çoxsaylı uğursuz giriş cəhdinə görə hesab müvəqqəti bloklanıb.",
                    lang),
                "ACCOUNT_LOCKED");
        }

        IdentitySignInResult signInResult = await _signInManager.CheckPasswordSignInAsync(
            user,
            request.Password,
            lockoutOnFailure: true);

        if (signInResult.IsLockedOut)
        {
            IList<string> lockedRoles = await _userManager.GetRolesAsync(user);
            string lockedRole = TokenService.ResolvePrimaryRole(lockedRoles);

            await _auditService.LogAsync(
                userId: user.Id,
                userName: user.Email ?? user.UserName ?? lookup,
                role: lockedRole,
                action: "AccountLockedOut",
                entityName: nameof(ApplicationUser),
                entityId: user.Id.ToString(CultureInfo.InvariantCulture),
                details: new { reason = "MaxFailedAccessAttempts" },
                ip: clientIp,
                saveChanges: true,
                cancellationToken: cancellationToken);

            _logger.LogWarning("Account locked after repeated failed API logins for userId={UserId} from IP '{Ip}'.", user.Id, clientIp ?? "unknown");

            return Result<AuthResponse>.Locked(
                LocalizedText.Pick(
                    "Account is locked for 15 minutes after 5 failed login attempts.",
                    "5 uğursuz giriş cəhdindən sonra hesab 15 dəqiqəlik bloklandı.",
                    lang),
                "ACCOUNT_LOCKED");
        }

        if (!signInResult.Succeeded)
        {
            return Result<AuthResponse>.Unauthorized(
                LocalizedText.Pick("Invalid email or password.", "E-poçt və ya şifrə yanlışdır.", lang),
                "INVALID_CREDENTIALS");
        }

        user.LastLoginUtc = _timeProvider.GetUtcNow().UtcDateTime;
        await _userManager.UpdateAsync(user);

        if (guestCartToken.HasValue)
        {
            await _cartMergeService.MergeGuestCartAsync(user.Id, guestCartToken.Value, cancellationToken);
        }

        IList<string> roles = await _userManager.GetRolesAsync(user);
        string primaryRole = TokenService.ResolvePrimaryRole(roles);
        AccessTokenResult accessToken = _tokenService.GenerateAccessToken(user, roles.ToList());
        GeneratedRefreshToken refreshToken = _tokenService.GenerateRefreshToken();
        await _tokenService.IssueRefreshTokenAsync(user.Id, refreshToken.TokenHash, clientIp, cancellationToken);

        await _auditService.LogAsync(
            userId: user.Id,
            userName: user.Email ?? user.UserName ?? lookup,
            role: primaryRole,
            action: "UserLoggedIn",
            entityName: nameof(ApplicationUser),
            entityId: user.Id.ToString(CultureInfo.InvariantCulture),
            details: new { mergedGuestCart = guestCartToken.HasValue },
            ip: clientIp,
            saveChanges: true,
            cancellationToken: cancellationToken);

        return Result<AuthResponse>.Success(
            BuildAuthResponse(user, primaryRole, accessToken, refreshToken.PlaintextToken));
    }

    /// <inheritdoc />
    public async Task<Result<AuthResponse>> RefreshAsync(
        RefreshRequest request,
        string? clientIp,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        Result<RefreshRotationResult> rotated = await _tokenService.RotateRefreshTokenAsync(
            request.RefreshToken,
            clientIp,
            cancellationToken);

        if (rotated.IsFailure || rotated.Value is null)
        {
            return Result<AuthResponse>.Failure(
                rotated.ErrorMessage ?? "Refresh token is invalid or expired.",
                rotated.ErrorKind,
                rotated.ErrorCode);
        }

        RefreshRotationResult val = rotated.Value;
        return Result<AuthResponse>.Success(
            BuildAuthResponse(val.User, val.PrimaryRole, val.AccessToken, val.NewRefreshToken.PlaintextToken));
    }

    /// <inheritdoc />
    public async Task<Result> LogoutAsync(
        int userId,
        string? refreshToken,
        CancellationToken cancellationToken = default)
    {
        int revokedCount;
        if (!string.IsNullOrWhiteSpace(refreshToken))
        {
            bool revoked = await _tokenService.RevokeRefreshTokenAsync(userId, refreshToken, cancellationToken);
            revokedCount = revoked ? 1 : 0;
        }
        else
        {
            revokedCount = await _tokenService.RevokeAllRefreshTokensAsync(userId, cancellationToken);
        }

        await _auditService.LogAsync(
            action: "UserLoggedOut",
            entityName: nameof(ApplicationUser),
            entityId: userId.ToString(CultureInfo.InvariantCulture),
            details: new { revokedTokens = revokedCount, targetedRevoke = !string.IsNullOrWhiteSpace(refreshToken) },
            saveChanges: true,
            cancellationToken: cancellationToken);

        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result> ChangePasswordAsync(
        int userId,
        ChangePasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        ApplicationUser? user = await _userManager.FindByIdAsync(userId.ToString(CultureInfo.InvariantCulture));
        if (user is null || !user.IsActive)
        {
            return Result.NotFound(
                LocalizedText.Pick("User account was not found.", "İstifadəçi hesabı tapılmadı.", _localization.GetCurrentLanguage()),
                "USER_NOT_FOUND");
        }

        IdentityResult changeResult = await _userManager.ChangePasswordAsync(
            user,
            request.CurrentPassword,
            request.NewPassword);

        if (!changeResult.Succeeded)
        {
            return MapIdentityErrors(changeResult);
        }

        await _tokenService.RevokeAllRefreshTokensAsync(user.Id, cancellationToken);

        await _auditService.LogAsync(
            action: "PasswordChanged",
            entityName: nameof(ApplicationUser),
            entityId: user.Id.ToString(CultureInfo.InvariantCulture),
            details: new { sessionsRevoked = true },
            saveChanges: true,
            cancellationToken: cancellationToken);

        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result<MeResponse>> GetMeAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        ApplicationUser? user = await _db.Users
            .AsNoTracking()
            .Include(u => u.CustomerProfile)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user is null || !user.IsActive)
        {
            return Result<MeResponse>.NotFound(
                LocalizedText.Pick("User account was not found.", "İstifadəçi hesabı tapılmadı.", _localization.GetCurrentLanguage()),
                "USER_NOT_FOUND");
        }

        IList<string> roles = await _userManager.GetRolesAsync(user);
        string primaryRole = TokenService.ResolvePrimaryRole(roles);

        return Result<MeResponse>.Success(MapMeResponse(user, primaryRole));
    }

    /// <inheritdoc />
    public async Task<Result<MeResponse>> UpdateMeAsync(
        int userId,
        UpdateMeRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        ApplicationUser? user = await _db.Users
            .Include(u => u.CustomerProfile)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user is null || !user.IsActive)
        {
            return Result<MeResponse>.NotFound(
                LocalizedText.Pick("User account was not found.", "İstifadəçi hesabı tapılmadı.", _localization.GetCurrentLanguage()),
                "USER_NOT_FOUND");
        }

        user.FullName = request.FullName.Trim();
        user.Language = request.Language;
        user.AvatarUrl = string.IsNullOrWhiteSpace(request.AvatarUrl) ? null : request.AvatarUrl.Trim();

        if (user.CustomerProfile is null)
        {
            user.CustomerProfile = new CustomerProfile
            {
                UserId = user.Id,
                Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim(),
                DefaultLanguage = request.Language,
                MarketingOptIn = request.MarketingOptIn,
                Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim()
            };
            _db.CustomerProfiles.Add(user.CustomerProfile);
        }
        else
        {
            user.CustomerProfile.Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim();
            user.CustomerProfile.DefaultLanguage = request.Language;
            user.CustomerProfile.MarketingOptIn = request.MarketingOptIn;
            user.CustomerProfile.Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();
        }

        await _db.SaveChangesAsync(cancellationToken);

        IList<string> roles = await _userManager.GetRolesAsync(user);
        string primaryRole = TokenService.ResolvePrimaryRole(roles);

        await _auditService.LogAsync(
            action: "ProfileUpdated",
            entityName: nameof(ApplicationUser),
            entityId: user.Id.ToString(CultureInfo.InvariantCulture),
            details: new { user.FullName, language = user.Language.ToString(), marketingOptIn = user.CustomerProfile.MarketingOptIn },
            saveChanges: true,
            cancellationToken: cancellationToken);

        return Result<MeResponse>.Success(MapMeResponse(user, primaryRole));
    }

    private static AuthResponse BuildAuthResponse(
        ApplicationUser user,
        string primaryRole,
        AccessTokenResult accessToken,
        string refreshToken) =>
        new(
            AccessToken: accessToken.Token,
            ExpiresUtc: accessToken.ExpiresUtc,
            RefreshToken: refreshToken,
            User: new AuthUserDto(
                Id: user.Id,
                Email: user.Email ?? string.Empty,
                FullName: user.FullName,
                Role: primaryRole,
                Language: user.Language));

    private static MeResponse MapMeResponse(ApplicationUser user, string primaryRole) =>
        new(
            Id: user.Id,
            Email: user.Email ?? string.Empty,
            FullName: user.FullName,
            Role: primaryRole,
            Language: user.Language,
            IsActive: user.IsActive,
            CreatedAtUtc: user.CreatedAtUtc,
            LastLoginUtc: user.LastLoginUtc,
            AvatarUrl: user.AvatarUrl,
            Phone: user.CustomerProfile?.Phone,
            MarketingOptIn: user.CustomerProfile?.MarketingOptIn ?? false,
            Notes: user.CustomerProfile?.Notes);

    private static Dictionary<string, string[]> BuildIdentityErrorDictionary(
        IdentityResult identityResult,
        string passwordFieldName)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        foreach (IdentityError error in identityResult.Errors)
        {
            string key = error.Code.Contains("Password", StringComparison.OrdinalIgnoreCase)
                ? passwordFieldName
                : error.Code.Contains("Email", StringComparison.OrdinalIgnoreCase)
                    ? "Email"
                    : "Identity";

            if (errors.TryGetValue(key, out string[]? existing))
            {
                errors[key] = existing.Concat(new[] { error.Description }).ToArray();
            }
            else
            {
                errors[key] = new[] { error.Description };
            }
        }

        return errors;
    }

    private static Result<T> MapIdentityErrors<T>(IdentityResult identityResult)
    {
        string summary = identityResult.Errors.FirstOrDefault()?.Description ?? "Identity validation failed.";
        return Result<T>.ValidationFailure(BuildIdentityErrorDictionary(identityResult, "Password"), summary);
    }

    private static Result MapIdentityErrors(IdentityResult identityResult)
    {
        string summary = identityResult.Errors.FirstOrDefault()?.Description ?? "Identity validation failed.";
        return Result.ValidationFailure(BuildIdentityErrorDictionary(identityResult, "NewPassword"), summary);
    }
}
