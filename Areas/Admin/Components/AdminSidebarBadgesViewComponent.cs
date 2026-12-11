// File: Areas/Admin/Components/AdminSidebarBadgesViewComponent.cs
using System.Threading.Tasks;
using Brasa.Data;
using Brasa.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Brasa.Areas.Admin.Components;

/// <summary>
/// Live badge counts displayed in the Admin sidebar navigation.
/// </summary>
public sealed record AdminSidebarBadgesModel(
    int OpenOrdersCount,
    int PendingReviewsCount,
    int UnreadMessagesCount);

/// <summary>
/// ViewComponent supplying live sidebar notification counts without coupling every controller to badge queries.
/// </summary>
public sealed class AdminSidebarBadgesViewComponent : ViewComponent
{
    private static readonly OrderStatus[] TerminalStatuses =
    {
        OrderStatus.Delivered,
        OrderStatus.ReadyForPickup,
        OrderStatus.Cancelled
    };

    private readonly BrasaDbContext _db;

    /// <summary>
    /// Initializes a new <see cref="AdminSidebarBadgesViewComponent"/>.
    /// </summary>
    public AdminSidebarBadgesViewComponent(BrasaDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Queries live badge counts for open orders, pending reviews, and unread contact messages.
    /// </summary>
    public async Task<IViewComponentResult> InvokeAsync()
    {
        int openOrders = await _db.Orders.AsNoTracking()
            .CountAsync(o => !TerminalStatuses.Contains(o.Status));
        int pendingReviews = await _db.Reviews.AsNoTracking()
            .CountAsync(r => r.Status == ReviewStatus.Pending);
        int unreadMessages = await _db.ContactMessages.AsNoTracking()
            .CountAsync(m => !m.IsRead);

        return View(new AdminSidebarBadgesModel(openOrders, pendingReviews, unreadMessages));
    }
}
