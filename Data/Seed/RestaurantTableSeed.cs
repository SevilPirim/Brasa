// File: Data/Seed/RestaurantTableSeed.cs
using Brasa.Domain.Entities;
using Brasa.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Brasa.Data.Seed;

/// <summary>
/// Seeds the 17 restaurant tables across Counter (C1-C3), MainHall (T1-T10), and Terrace (P1-P4)
/// mapped to a 1000x700 SVG floor-plan coordinate system (open kitchen top, counter below, main hall center, terrace right).
/// </summary>
public static class RestaurantTableSeed
{
    /// <summary>
    /// Applies fixed <see cref="RestaurantTable"/> seed rows to the EF Core model builder.
    /// </summary>
    public static void Seed(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<RestaurantTable>().HasData(
            // Chef's Counter (top below open kitchen pass: y = 150)
            CreateTable(1, "C1", "Counter 1", "Tezgah 1", DiningArea.Counter, 4, 110, 150, 150, 58, "counter", 1),
            CreateTable(2, "C2", "Counter 2", "Tezgah 2", DiningArea.Counter, 4, 285, 150, 150, 58, "counter", 2),
            CreateTable(3, "C3", "Counter 3", "Tezgah 3", DiningArea.Counter, 4, 460, 150, 150, 58, "counter", 3),

            // Main Hall (center: T1-T3 = 2 seats, T4-T7 = 4 seats, T8-T9 = 6 seats, T10 = 8 seats)
            CreateTable(4, "T1", "Table 1", "Masa 1", DiningArea.MainHall, 2, 80, 270, 90, 75, "round", 4),
            CreateTable(5, "T2", "Table 2", "Masa 2", DiningArea.MainHall, 2, 80, 385, 90, 75, "round", 5),
            CreateTable(6, "T3", "Table 3", "Masa 3", DiningArea.MainHall, 2, 80, 500, 90, 75, "round", 6),
            CreateTable(7, "T4", "Table 4", "Masa 4", DiningArea.MainHall, 4, 230, 270, 125, 85, "rect", 7),
            CreateTable(8, "T5", "Table 5", "Masa 5", DiningArea.MainHall, 4, 230, 390, 125, 85, "rect", 8),
            CreateTable(9, "T6", "Table 6", "Masa 6", DiningArea.MainHall, 4, 405, 270, 125, 85, "rect", 9),
            CreateTable(10, "T7", "Table 7", "Masa 7", DiningArea.MainHall, 4, 405, 390, 125, 85, "rect", 10),
            CreateTable(11, "T8", "Table 8", "Masa 8", DiningArea.MainHall, 6, 230, 525, 160, 95, "rect", 11),
            CreateTable(12, "T9", "Table 9", "Masa 9", DiningArea.MainHall, 6, 425, 525, 160, 95, "rect", 12),
            CreateTable(13, "T10", "Table 10", "Masa 10", DiningArea.MainHall, 8, 555, 280, 105, 190, "rect", 13),

            // Terrace (right wing: P1-P2 = 2 seats, P3-P4 = 4 seats)
            CreateTable(14, "P1", "Terrace 1", "Terras 1", DiningArea.Terrace, 2, 730, 150, 105, 80, "round", 14),
            CreateTable(15, "P2", "Terrace 2", "Terras 2", DiningArea.Terrace, 2, 855, 150, 105, 80, "round", 15),
            CreateTable(16, "P3", "Terrace 3", "Terras 3", DiningArea.Terrace, 4, 745, 290, 195, 105, "rect", 16),
            CreateTable(17, "P4", "Terrace 4", "Terras 4", DiningArea.Terrace, 4, 745, 455, 195, 105, "rect", 17));
    }

    private static RestaurantTable CreateTable(
        int id,
        string code,
        string nameEn,
        string nameAz,
        DiningArea area,
        int capacity,
        int x,
        int y,
        int width,
        int height,
        string shape,
        int sortOrder) => new()
        {
            Id = id,
            Code = code,
            NameEn = nameEn,
            NameAz = nameAz,
            Area = area,
            Capacity = capacity,
            FloorPlanX = x,
            FloorPlanY = y,
            FloorPlanWidth = width,
            FloorPlanHeight = height,
            Shape = shape,
            IsActive = true,
            SortOrder = sortOrder,
            CreatedAtUtc = SeedConstants.CreatedAtUtc
        };
}
