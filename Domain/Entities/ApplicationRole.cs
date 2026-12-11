// File: Domain/Entities/ApplicationRole.cs
using Microsoft.AspNetCore.Identity;

namespace Brasa.Domain.Entities;

/// <summary>
/// ASP.NET Core Identity role entity with integer primary key for BRASA role-based access control.
/// </summary>
public class ApplicationRole : IdentityRole<int>
{
    /// <summary>
    /// Initializes a new instance of <see cref="ApplicationRole"/>.
    /// </summary>
    public ApplicationRole()
    {
    }

    /// <summary>
    /// Initializes a new instance of <see cref="ApplicationRole"/> with the specified role name.
    /// </summary>
    /// <param name="roleName">Canonical role name (e.g., SuperAdmin, Admin, Customer).</param>
    public ApplicationRole(string roleName)
        : base(roleName)
    {
    }
}
