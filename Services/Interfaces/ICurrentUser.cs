// File: Services/Interfaces/ICurrentUser.cs
using Brasa.Domain.Enums;

namespace Brasa.Services.Interfaces;

/// <summary>
/// Exposes normalized caller identity, role, IP address, and language metadata from the active HTTP context.
/// </summary>
public interface ICurrentUser
{
    /// <summary>Authenticated numeric user identifier when signed in; otherwise null.</summary>
    int? UserId { get; }

    /// <summary>Primary assigned role of the caller (e.g., SuperAdmin, Admin, Customer); null if anonymous.</summary>
    string? Role { get; }

    /// <summary>Caller email or username for display and auditing; null if anonymous.</summary>
    string? UserName { get; }

    /// <summary>True when a valid authenticated principal is present on the current request.</summary>
    bool IsAuthenticated { get; }

    /// <summary>Resolved client IP address (respecting first <c>X-Forwarded-For</c> entry).</summary>
    string Ip { get; }

    /// <summary>Effective UI/response language resolved from token claim, query string, cookie, or header.</summary>
    Language Language { get; }
}
