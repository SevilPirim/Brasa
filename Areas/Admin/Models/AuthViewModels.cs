// File: Areas/Admin/Models/AuthViewModels.cs
using System.ComponentModel.DataAnnotations;

namespace Brasa.Areas.Admin.Models;

/// <summary>
/// Admin sign-in form model.
/// </summary>
public sealed class AdminLoginViewModel
{
    /// <summary>Administrator username.</summary>
    [Required(ErrorMessage = "Username is required.")]
    [MaxLength(60, ErrorMessage = "Username cannot exceed 60 characters.")]
    public string Username { get; set; } = string.Empty;

    /// <summary>Plaintext password submitted over HTTPS for verification.</summary>
    [Required(ErrorMessage = "Password is required.")]
    [DataType(DataType.Password)]
    [MaxLength(128, ErrorMessage = "Password cannot exceed 128 characters.")]
    public string Password { get; set; } = string.Empty;

    /// <summary>Persists the authentication cookie across browser restarts.</summary>
    public bool RememberMe { get; set; }

    /// <summary>Optional local URL to return to after successful sign-in.</summary>
    public string? ReturnUrl { get; set; }
}
