// File: Infrastructure/Health/BrasaDatabaseHealthCheck.cs
using System;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Data;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Brasa.Infrastructure.Health;

/// <summary>
/// Lightweight readiness health check verifying connectivity to the configured SQL Server database.
/// </summary>
public sealed class BrasaDatabaseHealthCheck : IHealthCheck
{
    private readonly BrasaDbContext _db;

    /// <summary>
    /// Initializes a new <see cref="BrasaDatabaseHealthCheck"/>.
    /// </summary>
    public BrasaDatabaseHealthCheck(BrasaDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            bool connected = await _db.Database.CanConnectAsync(cancellationToken);
            return connected
                ? HealthCheckResult.Healthy("SQL Server BrasaDb connection succeeded.")
                : HealthCheckResult.Unhealthy("SQL Server BrasaDb could not be reached.");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return HealthCheckResult.Unhealthy("SQL Server health probe threw an exception.", ex);
        }
    }
}
