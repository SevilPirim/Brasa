// File: Data/Seed/DatabaseSeeder.cs
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Domain.Entities;
using Brasa.Services.Search;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Brasa.Data.Seed;

/// <summary>
/// Idempotent hosted initializer running <see cref="IdentitySeed"/> and <see cref="DemoDataSeeder"/>
/// strictly in Development environments once EF Core migrations are applied.
/// </summary>
public sealed class DatabaseSeeder : IHostedService
{
    private readonly IServiceProvider _services;
    private readonly IHostEnvironment _environment;
    private readonly ILogger<DatabaseSeeder> _logger;

    /// <summary>
    /// Initializes a new <see cref="DatabaseSeeder"/>.
    /// </summary>
    public DatabaseSeeder(
        IServiceProvider services,
        IHostEnvironment environment,
        ILogger<DatabaseSeeder> logger)
    {
        _services = services;
        _environment = environment;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (!_environment.IsDevelopment())
        {
            return;
        }

        await using AsyncServiceScope scope = _services.CreateAsyncScope();
        IServiceProvider provider = scope.ServiceProvider;
        BrasaDbContext db = provider.GetRequiredService<BrasaDbContext>();

        try
        {
            if (!await db.Database.CanConnectAsync(cancellationToken))
            {
                _logger.LogWarning("DatabaseSeeder skipped: database is not reachable yet.");
                return;
            }

            IEnumerable<string> pendingMigrations = await db.Database.GetPendingMigrationsAsync(cancellationToken);
            if (pendingMigrations.Any())
            {
                _logger.LogInformation("Applying pending EF Core migrations before seeding Development data...");
                await db.Database.MigrateAsync(cancellationToken);
            }

            IdentitySeed.SeededIdentityAccounts accounts = await IdentitySeed.SeedAsync(provider);
            await DemoDataSeeder.SeedAsync(provider, accounts, cancellationToken);
            int backfilledCount = await BackfillMenuSearchTextAsync(db, cancellationToken);
            if (backfilledCount > 0)
            {
                _logger.LogInformation("Backfilled NormalizedSearchText for {Count} menu item(s).", backfilledCount);
            }

            await SeedVerification.VerifyAsync(provider, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "DatabaseSeeder could not complete startup seeding.");
        }
    }

    /// <summary>
    /// Idempotent synchronization ensuring <see cref="MenuItem.NormalizedSearchText"/> matches
    /// current bilingual fields, category names, and dietary flags across all menu items.
    /// </summary>
    public static async Task<int> BackfillMenuSearchTextAsync(
        BrasaDbContext db,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);

        List<MenuItem> allItems = await db.MenuItems
            .IgnoreQueryFilters()
            .Include(m => m.Category)
            .ToListAsync(cancellationToken);

        int updatedCount = 0;
        foreach (MenuItem item in allItems)
        {
            string expected = SearchTextBuilder.Build(item, item.Category);
            if (!string.Equals(item.NormalizedSearchText, expected, StringComparison.Ordinal))
            {
                item.NormalizedSearchText = expected;
                updatedCount++;
            }
        }

        if (updatedCount > 0)
        {
            await db.SaveChangesAsync(cancellationToken);
        }

        return updatedCount;
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
