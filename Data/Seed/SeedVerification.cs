// File: Data/Seed/SeedVerification.cs
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Brasa.Data.Seed;

/// <summary>
/// Development startup helper that verifies database connectivity and logs seeded table counts.
/// </summary>
public static class SeedVerification
{
    /// <summary>
    /// Queries counts across all seeded tables and logs diagnostics without throwing if the database is not yet created.
    /// </summary>
    public static async Task VerifyAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(services);

        await using AsyncServiceScope scope = services.CreateAsyncScope();
        ILoggerFactory loggerFactory = scope.ServiceProvider.GetRequiredService<ILoggerFactory>();
        ILogger logger = loggerFactory.CreateLogger("Brasa.Data.Seed.SeedVerification");
        BrasaDbContext db = scope.ServiceProvider.GetRequiredService<BrasaDbContext>();

        try
        {
            if (!await db.Database.CanConnectAsync(cancellationToken))
            {
                logger.LogWarning("SeedVerification skipped: database is not reachable yet (run EF Core migrations first).");
                return;
            }

            var counts = new List<(string Name, int Actual, int ExpectedMin)>
            {
                ("MenuCategories", await db.MenuCategories.CountAsync(cancellationToken), 5),
                ("MenuItems", await db.MenuItems.CountAsync(cancellationToken), 31),
                ("MenuItemOptions", await db.MenuItemOptions.CountAsync(cancellationToken), 10),
                ("MenuItemOptionLinks", await db.MenuItemOptionLinks.CountAsync(cancellationToken), 37),
                ("RestaurantTables", await db.RestaurantTables.CountAsync(cancellationToken), 17),
                ("RestaurantInfos", await db.RestaurantInfos.CountAsync(cancellationToken), 1),
                ("AppSettings", await db.AppSettings.CountAsync(cancellationToken), 18),
                ("AboutSections", await db.AboutSections.CountAsync(cancellationToken), 1),
                ("AboutStats", await db.AboutStats.CountAsync(cancellationToken), 4),
                ("Reviews (Approved)", await db.Reviews.CountAsync(r => r.Status == ReviewStatus.Approved, cancellationToken), 8),
                ("Reviews (Pending)", await db.Reviews.CountAsync(r => r.Status == ReviewStatus.Pending, cancellationToken), 2),
                ("ContactMessages", await db.ContactMessages.CountAsync(cancellationToken), 2),
                ("NewsletterSubscribers", await db.NewsletterSubscribers.CountAsync(cancellationToken), 2),
                ("AspNetRoles", await db.Roles.CountAsync(cancellationToken), 3),
                ("AspNetUsers", await db.Users.CountAsync(cancellationToken), 4),
                ("CustomerProfiles", await db.CustomerProfiles.CountAsync(cancellationToken), 1),
                ("ReviewReplies", await db.ReviewReplies.CountAsync(cancellationToken), 2)
            };

            foreach (var (name, actual, expectedMin) in counts)
            {
                if (actual < expectedMin)
                {
                    logger.LogWarning(
                        "SeedVerification count mismatch for {Entity}: found {Actual}, expected at least {ExpectedMin}.",
                        name, actual, expectedMin);
                }
                else
                {
                    logger.LogInformation(
                        "SeedVerification OK for {Entity}: {Actual} record(s).",
                        name, actual);
                }
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "SeedVerification could not inspect database tables (ensure migrations are applied).");
        }
    }
}
