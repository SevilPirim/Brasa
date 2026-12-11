// File: Services/Interfaces/IAuditService.cs
using System.Threading;
using System.Threading.Tasks;

namespace Brasa.Services.Interfaces;

/// <summary>
/// Persists structured administrative, security, and customer lifecycle audit logs to <c>AuditLogs</c>.
/// </summary>
public interface IAuditService
{
    /// <summary>
    /// Records an audit event using metadata resolved from <see cref="ICurrentUser"/>.
    /// </summary>
    Task LogAsync(
        string action,
        string entityName,
        string? entityId = null,
        object? details = null,
        bool saveChanges = true,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Records an audit event with explicit actor metadata (for pre-auth, login, or system operations).
    /// </summary>
    Task LogAsync(
        int? userId,
        string userName,
        string role,
        string action,
        string entityName,
        string? entityId = null,
        object? details = null,
        string? ip = null,
        bool saveChanges = true,
        CancellationToken cancellationToken = default);
}
