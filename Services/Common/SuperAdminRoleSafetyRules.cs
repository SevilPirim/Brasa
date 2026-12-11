// File: Services/Common/SuperAdminRoleSafetyRules.cs
using System;
using Brasa.Domain.Entities;
using Brasa.Domain.Enums;

namespace Brasa.Services.Common;

/// <summary>
/// Pure, unit-testable authorization and role-safety invariants enforced by SuperAdmin user management services.
/// </summary>
public static class SuperAdminRoleSafetyRules
{
    /// <summary>
    /// Validates the target role assigned when creating a new staff account.
    /// Only <see cref="UserRoleNames.Admin"/> or <see cref="UserRoleNames.SuperAdmin"/> are permitted.
    /// </summary>
    public static Result<string> ValidateCreateAdminRole(string? requestedRole, Language language)
    {
        string normalized = string.IsNullOrWhiteSpace(requestedRole)
            ? UserRoleNames.Admin
            : requestedRole.Trim();

        if (string.Equals(normalized, UserRoleNames.Admin, StringComparison.OrdinalIgnoreCase))
        {
            return Result<string>.Success(UserRoleNames.Admin);
        }

        if (string.Equals(normalized, UserRoleNames.SuperAdmin, StringComparison.OrdinalIgnoreCase))
        {
            return Result<string>.Success(UserRoleNames.SuperAdmin);
        }

        return Result<string>.ValidationFailure(
            "role",
            LocalizedText.Pick(
                "New staff role must be Admin or SuperAdmin.",
                "Yeni əməkdaş rolu Admin və ya SuperAdmin olmalıdır.",
                language),
            "INVALID_ADMIN_ROLE");
    }

    /// <summary>
    /// Enforces self-demotion and last-SuperAdmin retention guards when changing an account's role.
    /// </summary>
    public static Result<string> ValidateRoleChange(
        int actorUserId,
        int targetUserId,
        string targetCurrentRole,
        string? requestedNewRole,
        int activeSuperAdminCount,
        Language language)
    {
        if (actorUserId == targetUserId)
        {
            return Result<string>.Failure(
                LocalizedText.Pick(
                    "You cannot change your own role.",
                    "Öz rolunuzu dəyişdirə bilməzsiniz.",
                    language),
                ErrorKind.Forbidden,
                "CANNOT_CHANGE_OWN_ROLE");
        }

        string canonicalNewRole;
        if (string.Equals(requestedNewRole?.Trim(), UserRoleNames.Admin, StringComparison.OrdinalIgnoreCase))
        {
            canonicalNewRole = UserRoleNames.Admin;
        }
        else if (string.Equals(requestedNewRole?.Trim(), UserRoleNames.Customer, StringComparison.OrdinalIgnoreCase))
        {
            canonicalNewRole = UserRoleNames.Customer;
        }
        else if (string.Equals(requestedNewRole?.Trim(), UserRoleNames.SuperAdmin, StringComparison.OrdinalIgnoreCase))
        {
            canonicalNewRole = UserRoleNames.SuperAdmin;
        }
        else
        {
            return Result<string>.ValidationFailure(
                "role",
                LocalizedText.Pick(
                    "Target role must be Admin, Customer, or SuperAdmin.",
                    "Hədəf rol Admin, Customer və ya SuperAdmin olmalıdır.",
                    language),
                "INVALID_TARGET_ROLE");
        }

        bool isDemotingSuperAdmin =
            string.Equals(targetCurrentRole, UserRoleNames.SuperAdmin, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(canonicalNewRole, UserRoleNames.SuperAdmin, StringComparison.OrdinalIgnoreCase);

        if (isDemotingSuperAdmin && activeSuperAdminCount <= 1)
        {
            return Result<string>.Conflict(
                LocalizedText.Pick(
                    "Cannot remove or demote the last active SuperAdmin account.",
                    "Sonuncu aktiv SuperAdmin hesabının rolunu aşağı salmaq olmaz.",
                    language),
                "CANNOT_REMOVE_LAST_SUPERADMIN");
        }

        return Result<string>.Success(canonicalNewRole);
    }

    /// <summary>
    /// Enforces self-lockout and last-SuperAdmin availability guards when toggling <c>IsActive</c>.
    /// </summary>
    public static Result ValidateActiveStateChange(
        int actorUserId,
        int targetUserId,
        string targetRole,
        bool newIsActive,
        int activeSuperAdminCount,
        Language language)
    {
        if (!newIsActive && actorUserId == targetUserId)
        {
            return Result.Failure(
                LocalizedText.Pick(
                    "You cannot disable your own active SuperAdmin account.",
                    "Öz aktiv SuperAdmin hesabınızı deaktiv edə bilməzsiniz.",
                    language),
                ErrorKind.Forbidden,
                "CANNOT_DISABLE_SELF");
        }

        if (!newIsActive &&
            string.Equals(targetRole, UserRoleNames.SuperAdmin, StringComparison.OrdinalIgnoreCase) &&
            activeSuperAdminCount <= 1)
        {
            return Result.Conflict(
                LocalizedText.Pick(
                    "Cannot disable the last active SuperAdmin account.",
                    "Sonuncu aktiv SuperAdmin hesabını deaktiv etmək olmaz.",
                    language),
                "CANNOT_DISABLE_LAST_SUPERADMIN");
        }

        return Result.Success();
    }

    /// <summary>
    /// Enforces self-deletion and last-SuperAdmin guards when soft-deleting an admin user.
    /// </summary>
    public static Result ValidateSoftDeleteAdmin(
        int actorUserId,
        int targetUserId,
        string targetRole,
        int activeSuperAdminCount,
        Language language)
    {
        if (actorUserId == targetUserId)
        {
            return Result.Failure(
                LocalizedText.Pick(
                    "You cannot delete your own account.",
                    "Öz hesabınızı silə bilməzsiniz.",
                    language),
                ErrorKind.Forbidden,
                "CANNOT_DELETE_SELF");
        }

        if (string.Equals(targetRole, UserRoleNames.SuperAdmin, StringComparison.OrdinalIgnoreCase) &&
            activeSuperAdminCount <= 1)
        {
            return Result.Conflict(
                LocalizedText.Pick(
                    "Cannot remove the last active SuperAdmin account.",
                    "Sonuncu aktiv SuperAdmin hesabını silmək olmaz.",
                    language),
                "CANNOT_REMOVE_LAST_SUPERADMIN");
        }

        return Result.Success();
    }
}
