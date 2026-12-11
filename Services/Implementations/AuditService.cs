// File: Services/Implementations/AuditService.cs
using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Data;
using Brasa.Domain.Entities;
using Brasa.Services.Interfaces;

namespace Brasa.Services.Implementations;

/// <summary>
/// Persistent audit logging service recording actor metadata and JSON event payloads into <see cref="BrasaDbContext.AuditLogs"/>.
/// </summary>
public sealed class AuditService : IAuditService
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    private readonly BrasaDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new <see cref="AuditService"/>.
    /// </summary>
    public AuditService(
        BrasaDbContext db,
        ICurrentUser currentUser,
        TimeProvider timeProvider)
    {
        _db = db;
        _currentUser = currentUser;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public Task LogAsync(
        string action,
        string entityName,
        string? entityId = null,
        object? details = null,
        bool saveChanges = true,
        CancellationToken cancellationToken = default)
    {
        return LogAsync(
            userId: _currentUser.UserId,
            userName: _currentUser.UserName ?? "anonymous",
            role: _currentUser.Role ?? "Anonymous",
            action: action,
            entityName: entityName,
            entityId: entityId,
            details: details,
            ip: _currentUser.Ip,
            saveChanges: saveChanges,
            cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public async Task LogAsync(
        int? userId,
        string userName,
        string role,
        string action,
        string entityName,
        string? entityId = null,
        object? details = null,
        string? ip = null,
        bool saveChanges = true,
        CancellationToken cancellationToken = default)
    {
        string detailsJson = details switch
        {
            null => "{}",
            string rawJson when !string.IsNullOrWhiteSpace(rawJson) => rawJson,
            _ => JsonSerializer.Serialize(details, SerializerOptions)
        };

        var entry = new AuditLog
        {
            UserId = userId,
            UserName = Truncate(string.IsNullOrWhiteSpace(userName) ? "anonymous" : userName, 160),
            Role = Truncate(string.IsNullOrWhiteSpace(role) ? "Anonymous" : role, 40),
            Action = Truncate(action, 100),
            EntityName = Truncate(entityName, 80),
            EntityId = entityId is null ? null : Truncate(entityId, 64),
            DetailsJson = detailsJson,
            Ip = ip is null ? null : Truncate(ip, 64),
            CreatedAtUtc = _timeProvider.GetUtcNow().UtcDateTime
        };

        _db.AuditLogs.Add(entry);

        if (saveChanges)
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
    }

    private static string Truncate(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..maxLength];
}
