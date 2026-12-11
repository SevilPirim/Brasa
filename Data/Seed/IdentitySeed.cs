// File: Data/Seed/IdentitySeed.cs
using System;
using System.Linq;
using System.Threading.Tasks;
using Brasa.Domain.Entities;
using Brasa.Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Brasa.Data.Seed;

/// <summary>
/// Idempotent ASP.NET Core Identity seeder for canonical BRASA roles and the 4 demo accounts.
/// </summary>
public static class IdentitySeed
{
    /// <summary>Canonical email address for the seeded SuperAdmin demo account.</summary>
    public const string SuperAdminEmail = "superadmin@brasa.test";

    /// <summary>Canonical email address for the seeded Admin demo account.</summary>
    public const string AdminEmail = "admin@brasa.test";

    /// <summary>Canonical email address for the seeded Aysel customer demo account (with sample activity).</summary>
    public const string AyselEmail = "aysel@brasa.test";

    /// <summary>Canonical email address for the seeded Murad customer demo account (empty for fresh testing).</summary>
    public const string MuradEmail = "murad@brasa.test";

    /// <summary>
    /// Ensures SuperAdmin, Admin, and Customer roles and all 4 demo users exist with deterministic passwords.
    /// </summary>
    public static async Task<SeededIdentityAccounts> SeedAsync(IServiceProvider provider)
    {
        ArgumentNullException.ThrowIfNull(provider);

        RoleManager<ApplicationRole> roleManager = provider.GetRequiredService<RoleManager<ApplicationRole>>();
        UserManager<ApplicationUser> userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        ILogger logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger("Brasa.Data.Seed.IdentitySeed");

        await EnsureRolesAsync(roleManager);

        ApplicationUser superAdmin = await EnsureUserAsync(
            userManager,
            email: SuperAdminEmail,
            userName: "superadmin",
            fullName: "Nadia Aliyev",
            language: Language.En,
            role: UserRoleNames.SuperAdmin,
            password: "SuperAdmin#2025");

        ApplicationUser admin = await EnsureUserAsync(
            userManager,
            email: AdminEmail,
            userName: "admin",
            fullName: "Kamran Mammadov",
            language: Language.Az,
            role: UserRoleNames.Admin,
            password: "Admin#2025");

        ApplicationUser aysel = await EnsureUserAsync(
            userManager,
            email: AyselEmail,
            userName: AyselEmail,
            fullName: "Aysel Hasanova",
            language: Language.En,
            role: UserRoleNames.Customer,
            password: "Customer#2025");

        ApplicationUser murad = await EnsureUserAsync(
            userManager,
            email: MuradEmail,
            userName: MuradEmail,
            fullName: "Murad Karimov",
            language: Language.Az,
            role: UserRoleNames.Customer,
            password: "Customer#2025");

        logger.LogInformation("IdentitySeed verified 3 roles and 4 demo accounts.");
        return new SeededIdentityAccounts(superAdmin, admin, aysel, murad);
    }

    private static async Task EnsureRolesAsync(RoleManager<ApplicationRole> roleManager)
    {
        string[] roles =
        {
            UserRoleNames.SuperAdmin,
            UserRoleNames.Admin,
            UserRoleNames.Customer
        };

        foreach (string roleName in roles)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                IdentityResult result = await roleManager.CreateAsync(new ApplicationRole(roleName));
                if (!result.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Failed to create role '{roleName}': {string.Join("; ", result.Errors.Select(e => e.Description))}");
                }
            }
        }
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string userName,
        string fullName,
        Language language,
        string role,
        string password)
    {
        ApplicationUser? user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = userName,
                Email = email,
                FullName = fullName,
                Language = language,
                IsActive = true,
                EmailConfirmed = true,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            };

            IdentityResult createResult = await userManager.CreateAsync(user, password);
            if (!createResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Failed to create user '{email}': {string.Join("; ", createResult.Errors.Select(e => e.Description))}");
            }
        }
        else if (!await userManager.CheckPasswordAsync(user, password))
        {
            // Keep deterministic demo credentials synchronized when re-seeding an existing dev database.
            string resetToken = await userManager.GeneratePasswordResetTokenAsync(user);
            IdentityResult resetResult = await userManager.ResetPasswordAsync(user, resetToken, password);
            if (!resetResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Failed to synchronize demo password for '{email}': {string.Join("; ", resetResult.Errors.Select(e => e.Description))}");
            }
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            IdentityResult roleResult = await userManager.AddToRoleAsync(user, role);
            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Failed to assign role '{role}' to '{email}': {string.Join("; ", roleResult.Errors.Select(e => e.Description))}");
            }
        }

        return user;
    }

    /// <summary>
    /// Container for seeded Identity demo accounts returned by <see cref="SeedAsync"/>.
    /// </summary>
    public sealed record SeededIdentityAccounts(
        ApplicationUser SuperAdmin,
        ApplicationUser Admin,
        ApplicationUser Aysel,
        ApplicationUser Murad);
}
