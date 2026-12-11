// File: Services/Implementations/CartMergeService.cs
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Data;
using Brasa.Domain.Entities;
using Brasa.Domain.Enums;
using Brasa.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Brasa.Services.Implementations;

/// <summary>
/// Merges anonymous guest carts identified by <c>X-Cart-Token</c> into authenticated customer carts.
/// </summary>
public sealed class CartMergeService : ICartMergeService
{
    private const int MaxItemQuantity = 20;

    private readonly BrasaDbContext _db;
    private readonly IAuditService _auditService;
    private readonly ICurrentUser _currentUser;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new <see cref="CartMergeService"/>.
    /// </summary>
    public CartMergeService(
        BrasaDbContext db,
        IAuditService auditService,
        ICurrentUser currentUser,
        TimeProvider timeProvider)
    {
        _db = db;
        _auditService = auditService;
        _currentUser = currentUser;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task MergeGuestCartAsync(
        int customerUserId,
        Guid guestCartToken,
        CancellationToken cancellationToken = default)
    {
        if (guestCartToken == Guid.Empty)
        {
            return;
        }

        Cart? guestCart = await _db.Carts
            .Include(c => c.Items)
                .ThenInclude(i => i.AddOnOptions)
            .FirstOrDefaultAsync(
                c => c.AnonymousToken == guestCartToken &&
                     c.Status == CartStatus.Active &&
                     c.CustomerUserId == null,
                cancellationToken);

        if (guestCart is null)
        {
            return;
        }

        DateTime utcNow = _timeProvider.GetUtcNow().UtcDateTime;

        Cart? userCart = await _db.Carts
            .Include(c => c.Items)
                .ThenInclude(i => i.AddOnOptions)
            .FirstOrDefaultAsync(
                c => c.CustomerUserId == customerUserId && c.Status == CartStatus.Active,
                cancellationToken);

        string? customerUserName = await _db.Users
            .AsNoTracking()
            .Where(u => u.Id == customerUserId)
            .Select(u => u.UserName ?? u.Email)
            .FirstOrDefaultAsync(cancellationToken);

        if (userCart is null)
        {
            // Transfer ownership in place when the customer does not have an existing active cart.
            guestCart.CustomerUserId = customerUserId;
            guestCart.AnonymousToken = null;
            guestCart.UpdatedAtUtc = utcNow;

            await _auditService.LogAsync(
                userId: customerUserId,
                userName: customerUserName ?? $"customer:{customerUserId}",
                role: UserRoleNames.Customer,
                action: "GuestCartMerged",
                entityName: nameof(Cart),
                entityId: guestCart.Id.ToString(),
                details: new
                {
                    guestCartToken,
                    guestCartId = guestCart.Id,
                    targetCartId = guestCart.Id,
                    transferredInPlace = true,
                    mergedItemCount = guestCart.Items.Count
                },
                ip: _currentUser.Ip,
                saveChanges: false,
                cancellationToken: cancellationToken);

            await _db.SaveChangesAsync(cancellationToken);
            return;
        }

        if (guestCart.Items.Count > 0)
        {
            Dictionary<string, CartItem> existingByKey = userCart.Items
                .GroupBy(BuildLineKey, StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);

            foreach (CartItem guestItem in guestCart.Items)
            {
                string key = BuildLineKey(guestItem);
                if (existingByKey.TryGetValue(key, out CartItem? existing))
                {
                    existing.Quantity = Math.Clamp(existing.Quantity + guestItem.Quantity, 1, MaxItemQuantity);
                    continue;
                }

                var cloned = new CartItem
                {
                    MenuItemId = guestItem.MenuItemId,
                    IsGiftCard = guestItem.IsGiftCard,
                    GiftCardAmountUsd = guestItem.GiftCardAmountUsd,
                    GiftCardAmountAzn = guestItem.GiftCardAmountAzn,
                    Quantity = Math.Clamp(guestItem.Quantity, 1, MaxItemQuantity),
                    Note = guestItem.Note,
                    DonenessOptionId = guestItem.DonenessOptionId,
                    SideOptionId = guestItem.SideOptionId
                };

                foreach (CartItemOption opt in guestItem.AddOnOptions)
                {
                    cloned.AddOnOptions.Add(new CartItemOption
                    {
                        MenuItemOptionId = opt.MenuItemOptionId
                    });
                }

                userCart.Items.Add(cloned);
                existingByKey[key] = cloned;
            }
        }

        guestCart.Status = CartStatus.Abandoned;
        guestCart.AnonymousToken = null;
        guestCart.UpdatedAtUtc = utcNow;
        userCart.UpdatedAtUtc = utcNow;

        await _auditService.LogAsync(
            userId: customerUserId,
            userName: customerUserName ?? $"customer:{customerUserId}",
            role: UserRoleNames.Customer,
            action: "GuestCartMerged",
            entityName: nameof(Cart),
            entityId: userCart.Id.ToString(),
            details: new
            {
                guestCartToken,
                guestCartId = guestCart.Id,
                targetCartId = userCart.Id,
                transferredInPlace = false,
                mergedItemCount = guestCart.Items.Count
            },
            ip: _currentUser.Ip,
            saveChanges: false,
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
    }

    private static string BuildLineKey(CartItem item)
    {
        string addOns = string.Join(
            ",",
            item.AddOnOptions
                .Select(o => o.MenuItemOptionId)
                .OrderBy(id => id));

        string note = (item.Note ?? string.Empty).Trim();

        return item.IsGiftCard
            ? $"GC|{item.GiftCardAmountUsd:F2}|{item.GiftCardAmountAzn:F2}|{note}"
            : $"ITEM|{item.MenuItemId}|{item.DonenessOptionId}|{item.SideOptionId}|{addOns}|{note}";
    }
}
