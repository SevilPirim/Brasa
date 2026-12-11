// File: Data/Seed/RestaurantInfoSeed.cs
using System;
using Brasa.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Brasa.Data.Seed;

/// <summary>
/// Seeds the default universal restaurant info, operating schedule, and map configuration.
/// </summary>
public static class RestaurantInfoSeed
{
    /// <summary>
    /// Applies the fixed <see cref="RestaurantInfo"/> seed row to the EF Core model builder.
    /// </summary>
    public static void Seed(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<RestaurantInfo>().HasData(
            new RestaurantInfo
            {
                Id = 1,
                BrandName = "BRASA",
                AddressEn = "Foundry Timber Arcade, Pavilion 04 · Open-Fire Dining",
                AddressAz = "Sənətkarlar Ağac Qalereyası, Pavilyon 04 · Açıq Ocaq Restoranı",
                Phone = "+00 000 000 00 00",
                Email = "reservations@brasa-hearth.example",
                WorkingHoursEn = "Open daily 12:00-00:00 (Kitchen closes 23:00)",
                WorkingHoursAz = "Hər gün 12:00-00:00 (Mətbəx 23:00-da bağlanır)",
                OpeningTime = new TimeSpan(12, 0, 0),
                KitchenClosingTime = new TimeSpan(23, 0, 0),
                ClosingTime = new TimeSpan(23, 59, 0),
                Latitude = 40.377670m,
                Longitude = 49.892010m,
                MapZoom = 15,
                InstagramUrl = "https://instagram.com/brasa.hearth",
                TaglineEn = "Oak embers, honest cuts, unhurried nights.",
                TaglineAz = "Palıd közü, seçmə kəsimlər və tələsməyən axşamlar.",
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            });
    }
}
