// File: Services/Background/OrderProgressionService.cs
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Data;
using Brasa.Domain.Entities;
using Brasa.Domain.Enums;
using Brasa.Services.Common;
using Brasa.Services.Implementations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Brasa.Services.Background;

/// <summary>
/// Background <see cref="IHostedService"/> advancing active orders through kitchen and delivery stages every 2.2 seconds
/// when live order simulation is enabled.
/// </summary>
public sealed class OrderProgressionService : BackgroundService
{
    private static readonly OrderStatus[] ActiveStatuses =
    {
        OrderStatus.Received,
        OrderStatus.OnTheFire,
        OrderStatus.OnTheWay,
        OrderStatus.Packed
    };

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IOptionsMonitor<OrderSimulationOptions> _optionsMonitor;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<OrderProgressionService> _logger;

    /// <summary>
    /// Initializes a new <see cref="OrderProgressionService"/>.
    /// </summary>
    public OrderProgressionService(
        IServiceScopeFactory scopeFactory,
        IOptionsMonitor<OrderSimulationOptions> optionsMonitor,
        TimeProvider timeProvider,
        ILogger<OrderProgressionService> logger)
    {
        _scopeFactory = scopeFactory;
        _optionsMonitor = optionsMonitor;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        int intervalMs = Math.Clamp(_optionsMonitor.CurrentValue.IntervalMs, 500, 60_000);
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(intervalMs));

        while (!stoppingToken.IsCancellationRequested && await timer.WaitForNextTickAsync(stoppingToken))
        {
            await ProcessTickSafeAsync(stoppingToken);
        }
    }

    private async Task ProcessTickSafeAsync(CancellationToken stoppingToken)
    {
        OrderSimulationOptions options = _optionsMonitor.CurrentValue;
        if (!options.Enabled)
        {
            return;
        }

        try
        {
            await using AsyncServiceScope scope = _scopeFactory.CreateAsyncScope();
            BrasaDbContext db = scope.ServiceProvider.GetRequiredService<BrasaDbContext>();

            if (!await db.Database.CanConnectAsync(stoppingToken))
            {
                return;
            }

            AppSettingsReader settingsReader = scope.ServiceProvider.GetRequiredService<AppSettingsReader>();
            BrasaOperationalSettings settings = await settingsReader.GetAsync(stoppingToken);
            if (!settings.LiveOrderSimulationEnabled)
            {
                return;
            }

            DateTime utcNow = _timeProvider.GetUtcNow().UtcDateTime;
            TimeSpan minStepDelay = TimeSpan.FromMilliseconds(Math.Max(500, options.IntervalMs));

            List<Order> candidates = await db.Orders
                .Include(o => o.StatusHistory)
                .Where(o => ActiveStatuses.Contains(o.Status))
                .OrderBy(o => o.CreatedAtUtc)
                .Take(Math.Clamp(options.BatchSize, 1, 100))
                .ToListAsync(stoppingToken);

            int updatedCount = 0;
            foreach (Order order in candidates)
            {
                DateTime lastChangedUtc = order.StatusHistory.Count > 0
                    ? order.StatusHistory.Max(h => h.ChangedAtUtc)
                    : order.CreatedAtUtc;

                if (utcNow - lastChangedUtc < minStepDelay)
                {
                    continue;
                }

                OrderStatus? next = OrderService.GetNextStatus(order.OrderType, order.Status);
                if (next is null)
                {
                    continue;
                }

                order.Status = next.Value;
                order.StatusHistory.Add(new OrderStatusHistory
                {
                    Status = next.Value,
                    ChangedAtUtc = utcNow,
                    ChangedBy = "OrderProgressionService",
                    NoteEn = OrderService.GetStatusNote(next.Value, Language.En),
                    NoteAz = OrderService.GetStatusNote(next.Value, Language.Az)
                });
                updatedCount++;
            }

            if (updatedCount > 0)
            {
                await db.SaveChangesAsync(stoppingToken);
                _logger.LogDebug("OrderProgressionService advanced {Count} active order(s).", updatedCount);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "OrderProgressionService tick encountered an error.");
        }
    }
}
