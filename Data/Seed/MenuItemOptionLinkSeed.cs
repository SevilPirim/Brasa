// File: Data/Seed/MenuItemOptionLinkSeed.cs
using System.Collections.Generic;
using Brasa.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Brasa.Data.Seed;

/// <summary>
/// Seeds many-to-many option links for Meat, Pizza, and Side menu items.
/// </summary>
public static class MenuItemOptionLinkSeed
{
    private static readonly int[] MeatItemIds = { 7, 8, 10 }; // ribeye, picanha, lamb
    private static readonly int[] SideItemIds = { 9, 11, 16 }; // shortrib, chicken, seabass
    private const int PizzaItemId = 12; // pizza

    private static readonly int[] MeatOptionIds = { 1, 2, 3, 4, 5, 6, 7, 8, 10 };
    private static readonly int[] SideOptionIds = { 5, 6, 7 };
    private static readonly int[] PizzaOptionIds = { 9 };

    /// <summary>
    /// Applies fixed <see cref="MenuItemOptionLink"/> seed rows to the EF Core model builder.
    /// </summary>
    public static void Seed(ModelBuilder modelBuilder)
    {
        var links = new List<MenuItemOptionLink>();
        int nextId = 1;

        foreach (int itemId in MeatItemIds)
        {
            nextId = AppendLinks(links, nextId, itemId, MeatOptionIds, defaultDonenessOptionId: 2, defaultSideOptionId: 5);
        }

        foreach (int itemId in SideItemIds)
        {
            int defaultSideId = itemId switch
            {
                9 => 7,  // 12-hour short rib -> Smoked mash
                16 => 6, // Whole sea bass -> Charred greens
                _ => 5   // Flame-grilled chicken -> Herb fries
            };

            nextId = AppendLinks(links, nextId, itemId, SideOptionIds, defaultDonenessOptionId: null, defaultSideOptionId: defaultSideId);
        }

        AppendLinks(links, nextId, PizzaItemId, PizzaOptionIds, defaultDonenessOptionId: null, defaultSideOptionId: null);

        modelBuilder.Entity<MenuItemOptionLink>().HasData(links);
    }

    private static int AppendLinks(
        List<MenuItemOptionLink> target,
        int startId,
        int menuItemId,
        int[] optionIds,
        int? defaultDonenessOptionId,
        int? defaultSideOptionId)
    {
        int currentId = startId;
        for (int index = 0; index < optionIds.Length; index++)
        {
            int optionId = optionIds[index];
            bool isDefault = optionId == defaultDonenessOptionId || optionId == defaultSideOptionId;

            target.Add(new MenuItemOptionLink
            {
                Id = currentId++,
                MenuItemId = menuItemId,
                MenuItemOptionId = optionId,
                SortOrder = index + 1,
                IsDefault = isDefault,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            });
        }

        return currentId;
    }
}
