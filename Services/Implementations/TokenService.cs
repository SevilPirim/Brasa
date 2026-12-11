// File: Services/Implementations/TokenService.cs
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Data;
using Brasa.Domain.Entities;
using Brasa.Domain.Enums;
using Brasa.Services.Common;
using Brasa.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Brasa.Services.Implementations;

/// <summary>
/// Implements JWT Bearer access token generation and SHA-256 hashed single-use refresh token rotation with reuse detection.
/// </summary>
public sealed class TokenService : ITokenService
{
    private readonly JwtOptions _options;
    private readonly BrasaDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IAuditService _auditService;
    private readonly ILocalizationService _localization;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<TokenService> _logger;

    /// <summary>
    /// Initializes a new <see cref="TokenService"/>.
    /// </summary>
    public TokenService(
        IOptions<JwtOptions> options,
        BrasaDbContext db,
        UserManager<ApplicationUser> userManager,
        IAuditService auditService,
        ILocalizationService localization,
        TimeProvider timeProvider,
        ILogger<TokenService> logger)
    {
        _options = options.Value;
        _db = db;
        _userManager = userManager;
        _auditService = auditService;
        _localization = localization;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    public AccessTokenResult GenerateAccessToken(ApplicationUser user, IReadOnlyList<string> roles)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(roles);

        DateTime utcNow = _timeProvider.GetUtcNow().UtcDateTime;
        DateTime expiresUtc = utcNow.AddMinutes(_options.AccessTokenMinutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString(CultureInfo.InvariantCulture)),
            new(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
            new(JwtRegisteredClaimNames.Name, user.FullName),
            new("lang", user.Language == Language.Az ? "az" : "en"),
            new("sst", ComputeSecurityStampFingerprint(user.SecurityStamp)),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))
        };

        if (roles.Count == 0)
        {
            claims.Add(new Claim("role", UserRoleNames.Customer));
        }
        else
        {
            foreach (string role in roles.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                claims.Add(new Claim("role", role));
            }
        }

        byte[] keyBytes = Encoding.UTF8.GetBytes(_options.SigningKey);
        var signingKey = new SymmetricSecurityKey(keyBytes);
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);

        var descriptor = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: utcNow,
            expires: expiresUtc,
            signingCredentials: credentials);

        var handler = new JwtSecurityTokenHandler();
        string encoded = handler.WriteToken(descriptor);

        return new AccessTokenResult(encoded, expiresUtc);
    }

    /// <inheritdoc />
    public GeneratedRefreshToken GenerateRefreshToken()
    {
        byte[] randomBytes = RandomNumberGenerator.GetBytes(64);
        string plaintext = Convert.ToBase64String(randomBytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');

        return new GeneratedRefreshToken(plaintext, HashToken(plaintext));
    }

    /// <inheritdoc />
    public string HashToken(string plaintextToken)
    {
        if (string.IsNullOrWhiteSpace(plaintextToken))
        {
            return string.Empty;
        }

        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(plaintextToken.Trim()));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    /// <inheritdoc />
    public async Task<RefreshToken> IssueRefreshTokenAsync(
        int userId,
        string tokenHash,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        DateTime utcNow = _timeProvider.GetUtcNow().UtcDateTime;

        var entity = new RefreshToken
        {
            UserId = userId,
            TokenHash = tokenHash,
            CreatedUtc = utcNow,
            ExpiresUtc = utcNow.AddDays(_options.RefreshTokenDays),
            CreatedByIp = string.IsNullOrWhiteSpace(ipAddress) ? null : ipAddress.Trim()
        };

        _db.RefreshTokens.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);
        return entity;
    }

    /// <inheritdoc />
    public async Task<Result<RefreshRotationResult>> RotateRefreshTokenAsync(
        string plaintextRefreshToken,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        Language language = _localization.GetCurrentLanguage();

        if (string.IsNullOrWhiteSpace(plaintextRefreshToken))
        {
            return Result<RefreshRotationResult>.Unauthorized(
                LocalizedText.Pick("Refresh token is required.", "Yeniləmə tokeni tələb olunur.", language),
                "INVALID_REFRESH_TOKEN");
        }

        string tokenHash = HashToken(plaintextRefreshToken);
        RefreshToken? existing = await _db.RefreshTokens
            .Include(rt => rt.User)
            .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash, cancellationToken);

        if (existing is null)
        {
            return Result<RefreshRotationResult>.Unauthorized(
                LocalizedText.Pick("Refresh token is invalid.", "Yeniləmə tokeni etibarsızdır.", language),
                "INVALID_REFRESH_TOKEN");
        }

        DateTime utcNow = _timeProvider.GetUtcNow().UtcDateTime;

        // Reuse detection: presenting any already-revoked token compromises the entire session family.
        if (existing.RevokedUtc.HasValue)
        {
            return await HandleReuseCompromiseAsync(existing, utcNow, ipAddress, language, cancellationToken);
        }

        if (existing.ExpiresUtc <= utcNow)
        {
            existing.RevokedUtc = utcNow;
            await _db.SaveChangesAsync(cancellationToken);

            return Result<RefreshRotationResult>.Unauthorized(
                LocalizedText.Pick(
                    "Refresh token has expired. Please sign in again.",
                    "Yeniləmə tokeninin müddəti bitib. Zəhmət olmasa yenidən daxil olun.",
                    language),
                "REFRESH_TOKEN_EXPIRED");
        }

        if (existing.User is null || !existing.User.IsActive)
        {
            return Result<RefreshRotationResult>.Failure(
                LocalizedText.Pick(
                    "Account is disabled or unavailable.",
                    "Hesab deaktiv edilib və ya əlçatan deyil.",
                    language),
                ErrorKind.Forbidden,
                "ACCOUNT_DISABLED");
        }

        if (await _userManager.IsLockedOutAsync(existing.User))
        {
            return Result<RefreshRotationResult>.Locked(
                LocalizedText.Pick(
                    "Account is temporarily locked due to repeated failed attempts.",
                    "Ardıcıl uğursuz cəhdlərə görə hesab müvəqqəti bloklanıb.",
                    language),
                "ACCOUNT_LOCKED");
        }

        GeneratedRefreshToken replacement = GenerateRefreshToken();
        var newTokenEntity = new RefreshToken
        {
            UserId = existing.UserId,
            TokenHash = replacement.TokenHash,
            CreatedUtc = utcNow,
            ExpiresUtc = utcNow.AddDays(_options.RefreshTokenDays),
            CreatedByIp = string.IsNullOrWhiteSpace(ipAddress) ? null : ipAddress.Trim()
        };

        // Atomically claim the single-use refresh token to eliminate concurrent rotation TOCTOU races.
        IExecutionStrategy strategy = _db.Database.CreateExecutionStrategy();
        bool claimedSuccessfully = await strategy.ExecuteAsync(async () =>
        {
            await using IDbContextTransaction tx = await _db.Database.BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                cancellationToken);

            int claimed = await _db.RefreshTokens
                .Where(rt => rt.Id == existing.Id && rt.RevokedUtc == null && rt.ExpiresUtc > utcNow)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(rt => rt.RevokedUtc, utcNow)
                    .SetProperty(rt => rt.ReplacedByTokenHash, replacement.TokenHash),
                    cancellationToken);

            if (claimed == 0)
            {
                await tx.RollbackAsync(cancellationToken);
                return false;
            }

            _db.RefreshTokens.Add(newTokenEntity);
            await _db.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
            return true;
        });

        if (!claimedSuccessfully)
        {
            _db.ChangeTracker.Clear();
            return await HandleReuseCompromiseAsync(existing, utcNow, ipAddress, language, cancellationToken);
        }

        IList<string> roles = await _userManager.GetRolesAsync(existing.User);
        AccessTokenResult accessToken = GenerateAccessToken(existing.User, roles.ToList());
        string primaryRole = ResolvePrimaryRole(roles);

        return Result<RefreshRotationResult>.Success(
            new RefreshRotationResult(existing.User, primaryRole, accessToken, replacement));
    }

    internal static string ComputeSecurityStampFingerprint(string? securityStamp)
    {
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(securityStamp ?? string.Empty));
        return Convert.ToHexString(hash).AsSpan(0, 16).ToString();
    }

    private async Task<Result<RefreshRotationResult>> HandleReuseCompromiseAsync(
        RefreshToken existing,
        DateTime utcNow,
        string? ipAddress,
        Language language,
        CancellationToken cancellationToken)
    {
        await RevokeReplacementChainAndActiveTokensAsync(existing, utcNow, cancellationToken);

        string actorRole = existing.User is not null
            ? ResolvePrimaryRole(await _userManager.GetRolesAsync(existing.User))
            : "Unknown";

        await _auditService.LogAsync(
            userId: existing.UserId,
            userName: existing.User?.Email ?? existing.User?.UserName ?? "unknown",
            role: actorRole,
            action: "RefreshTokenReuseDetected",
            entityName: nameof(RefreshToken),
            entityId: existing.Id.ToString(CultureInfo.InvariantCulture),
            details: new { existing.ReplacedByTokenHash, compromisedIp = ipAddress },
            ip: ipAddress,
            saveChanges: true,
            cancellationToken: cancellationToken);

        _logger.LogWarning(
            "Refresh token reuse detected for userId={UserId} from IP '{Ip}'. Revoked all active refresh tokens.",
            existing.UserId,
            ipAddress ?? "unknown");

        return Result<RefreshRotationResult>.Unauthorized(
            LocalizedText.Pick(
                "Refresh token reuse detected. All sessions have been revoked for security.",
                "Yeniləmə tokeninin təkrar istifadəsi aşkarlandı. Təhlükəsizlik üçün bütün sessiyalar ləğv edildi.",
                language),
            "REFRESH_TOKEN_REUSED");
    }

    /// <inheritdoc />
    public async Task<bool> RevokeRefreshTokenAsync(
        int userId,
        string plaintextRefreshToken,
        CancellationToken cancellationToken = default)
    {
        string tokenHash = HashToken(plaintextRefreshToken);
        if (string.IsNullOrEmpty(tokenHash))
        {
            return false;
        }

        RefreshToken? token = await _db.RefreshTokens
            .FirstOrDefaultAsync(rt => rt.UserId == userId && rt.TokenHash == tokenHash, cancellationToken);

        if (token is null || token.RevokedUtc.HasValue)
        {
            return false;
        }

        token.RevokedUtc = _timeProvider.GetUtcNow().UtcDateTime;
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    /// <inheritdoc />
    public async Task<int> RevokeAllRefreshTokensAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        DateTime utcNow = _timeProvider.GetUtcNow().UtcDateTime;
        List<RefreshToken> activeTokens = await _db.RefreshTokens
            .Where(rt => rt.UserId == userId && rt.RevokedUtc == null)
            .ToListAsync(cancellationToken);

        if (activeTokens.Count == 0)
        {
            return 0;
        }

        foreach (RefreshToken token in activeTokens)
        {
            token.RevokedUtc = utcNow;
        }

        await _db.SaveChangesAsync(cancellationToken);
        return activeTokens.Count;
    }

    internal static string ResolvePrimaryRole(IList<string> roles)
    {
        if (roles.Contains(UserRoleNames.SuperAdmin, StringComparer.OrdinalIgnoreCase))
        {
            return UserRoleNames.SuperAdmin;
        }

        if (roles.Contains(UserRoleNames.Admin, StringComparer.OrdinalIgnoreCase))
        {
            return UserRoleNames.Admin;
        }

        return roles.FirstOrDefault() ?? UserRoleNames.Customer;
    }

    private async Task RevokeReplacementChainAndActiveTokensAsync(
        RefreshToken reusedToken,
        DateTime utcNow,
        CancellationToken cancellationToken)
    {
        List<RefreshToken> userTokens = await _db.RefreshTokens
            .Where(rt => rt.UserId == reusedToken.UserId)
            .ToListAsync(cancellationToken);

        Dictionary<string, RefreshToken> byHash = userTokens
            .GroupBy(t => t.TokenHash, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);

        string? nextHash = reusedToken.ReplacedByTokenHash;
        var visited = new HashSet<string>(StringComparer.Ordinal);
        while (!string.IsNullOrEmpty(nextHash) && visited.Add(nextHash))
        {
            if (!byHash.TryGetValue(nextHash, out RefreshToken? child))
            {
                break;
            }

            if (!child.RevokedUtc.HasValue)
            {
                child.RevokedUtc = utcNow;
            }

            nextHash = child.ReplacedByTokenHash;
        }

        foreach (RefreshToken active in userTokens.Where(t => !t.RevokedUtc.HasValue))
        {
            active.RevokedUtc = utcNow;
        }

        await _db.SaveChangesAsync(cancellationToken);
    }
}
