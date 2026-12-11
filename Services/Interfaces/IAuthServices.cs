// File: Services/Interfaces/IAuthServices.cs
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Domain.Entities;
using Brasa.Domain.Enums;
using Brasa.Services.Common;
using Brasa.Services.DTOs;

namespace Brasa.Services.Interfaces;

/// <summary>
/// Generated JWT access token paired with its UTC expiration timestamp.
/// </summary>
public sealed record AccessTokenResult(string Token, DateTime ExpiresUtc);

/// <summary>
/// Generated opaque refresh token paired with its persisted SHA-256 hash.
/// </summary>
public sealed record GeneratedRefreshToken(string PlaintextToken, string TokenHash);

/// <summary>
/// Outcome of rotating a refresh token, containing refreshed access/refresh tokens and resolved user metadata.
/// </summary>
public sealed record RefreshRotationResult(
    ApplicationUser User,
    string PrimaryRole,
    AccessTokenResult AccessToken,
    GeneratedRefreshToken NewRefreshToken);

/// <summary>
/// Generates JWT access tokens and manages hashed single-use refresh tokens with reuse-chain revocation.
/// </summary>
public interface ITokenService
{
    /// <summary>
    /// Creates a signed JWT access token containing <c>sub</c>, <c>email</c>, <c>name</c>, <c>role</c>, and <c>lang</c> claims.
    /// </summary>
    AccessTokenResult GenerateAccessToken(ApplicationUser user, IReadOnlyList<string> roles);

    /// <summary>
    /// Creates a cryptographically random opaque refresh token and its SHA-256 hex hash.
    /// </summary>
    GeneratedRefreshToken GenerateRefreshToken();

    /// <summary>
    /// Computes the lowercase SHA-256 hex digest of an opaque refresh token.
    /// </summary>
    string HashToken(string plaintextToken);

    /// <summary>
    /// Persists a newly issued refresh token hash for the specified user.
    /// </summary>
    Task<RefreshToken> IssueRefreshTokenAsync(
        int userId,
        string tokenHash,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Validates and rotates a single-use refresh token, revoking the user's token chain upon reuse detection.
    /// </summary>
    Task<Result<RefreshRotationResult>> RotateRefreshTokenAsync(
        string plaintextRefreshToken,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Revokes a specific refresh token belonging to <paramref name="userId"/> if active.
    /// </summary>
    Task<bool> RevokeRefreshTokenAsync(
        int userId,
        string plaintextRefreshToken,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Revokes all active refresh tokens owned by <paramref name="userId"/>.
    /// </summary>
    Task<int> RevokeAllRefreshTokensAsync(
        int userId,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Merges an anonymous <c>X-Cart-Token</c> shopping cart into an authenticated customer cart.
/// </summary>
public interface ICartMergeService
{
    /// <summary>
    /// Transfers or merges items from an active anonymous cart into <paramref name="customerUserId"/>'s active cart.
    /// </summary>
    Task MergeGuestCartAsync(
        int customerUserId,
        Guid guestCartToken,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Handles JWT registration, sign-in, refresh token rotation, logout revocation, password changes, and caller profile management.
/// </summary>
public interface IAuthService
{
    /// <summary>
    /// Registers a new <see cref="UserRoleNames.Customer"/> account, creates its profile, optionally merges a guest cart, and issues tokens.
    /// </summary>
    Task<Result<AuthResponse>> RegisterAsync(
        RegisterRequest request,
        Guid? guestCartToken,
        string? clientIp,
        Language fallbackLanguage,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Authenticates an account with 5-attempt lockout protection, stamps <c>LastLoginUtc</c>, merges a guest cart, and issues tokens.
    /// </summary>
    Task<Result<AuthResponse>> LoginAsync(
        LoginRequest request,
        Guid? guestCartToken,
        string? clientIp,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Rotates a valid refresh token into a fresh access and refresh token pair.
    /// </summary>
    Task<Result<AuthResponse>> RefreshAsync(
        RefreshRequest request,
        string? clientIp,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Revokes the specified refresh token or all active tokens for the caller.
    /// </summary>
    Task<Result> LogoutAsync(
        int userId,
        string? refreshToken,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Changes the authenticated caller's password and revokes existing refresh tokens.
    /// </summary>
    Task<Result> ChangePasswordAsync(
        int userId,
        ChangePasswordRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves the authenticated caller's user and profile information.
    /// </summary>
    Task<Result<MeResponse>> GetMeAsync(
        int userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates the authenticated caller's profile fields and returns the updated snapshot.
    /// </summary>
    Task<Result<MeResponse>> UpdateMeAsync(
        int userId,
        UpdateMeRequest request,
        CancellationToken cancellationToken = default);
}
