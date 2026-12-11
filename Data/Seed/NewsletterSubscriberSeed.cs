// File: Data/Seed/NewsletterSubscriberSeed.cs
using System;
using Brasa.Domain.Entities;
using Brasa.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Brasa.Data.Seed;

/// <summary>
/// Seeds sample newsletter subscribers with complimentary first-visit dessert vouchers.
/// </summary>
public static class NewsletterSubscriberSeed
{
    /// <summary>
    /// Applies fixed <see cref="NewsletterSubscriber"/> seed rows to the EF Core model builder.
    /// </summary>
    public static void Seed(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<NewsletterSubscriber>().HasData(
            new NewsletterSubscriber
            {
                Id = 1,
                Email = "guest.fire@example.com",
                HasFirstVisitFreeDessert = true,
                FreeDessertRedeemed = false,
                FreeDessertCode = "BRASA-SW01",
                Language = Language.En,
                SubscribedAtUtc = new DateTime(2026, 1, 15, 18, 0, 0, DateTimeKind.Utc),
                IsActive = true,
                CreatedAtUtc = new DateTime(2026, 1, 15, 18, 0, 0, DateTimeKind.Utc)
            },
            new NewsletterSubscriber
            {
                Id = 2,
                Email = "qonaq.ocag@example.com",
                HasFirstVisitFreeDessert = true,
                FreeDessertRedeemed = false,
                FreeDessertCode = "BRASA-SW02",
                Language = Language.Az,
                SubscribedAtUtc = new DateTime(2026, 2, 1, 19, 20, 0, DateTimeKind.Utc),
                IsActive = true,
                CreatedAtUtc = new DateTime(2026, 2, 1, 19, 20, 0, DateTimeKind.Utc)
            });
    }
}
