// File: Data/Seed/DemoDataSeeder.cs
using System;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Domain.Entities;
using Brasa.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Brasa.Data.Seed;

/// <summary>
/// Idempotent Development-only seeder creating sample customer activity for <c>aysel@brasa.test</c>
/// while leaving <c>murad@brasa.test</c> empty for fresh API testing.
/// </summary>
public static class DemoDataSeeder
{
    /// <summary>
    /// Seeds Aysel's customer profile, saved address, 2 reservations (1 Confirmed upcoming, 1 Cancelled),
    /// 1 Delivered order, 1 Approved review, 1 official Admin reply, 1 pending Customer reply, and baseline audit log.
    /// </summary>
    public static async Task SeedAsync(
        IServiceProvider provider,
        IdentitySeed.SeededIdentityAccounts accounts,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(accounts);

        BrasaDbContext db = provider.GetRequiredService<BrasaDbContext>();
        ILogger logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger("Brasa.Data.Seed.DemoDataSeeder");

        ApplicationUser aysel = accounts.Aysel;
        ApplicationUser admin = accounts.Admin;
        ApplicationUser superAdmin = accounts.SuperAdmin;

        await EnsureAyselProfileAndAddressAsync(db, aysel, cancellationToken);
        await EnsureAyselReservationsAsync(db, aysel, cancellationToken);
        await EnsureAyselDeliveredOrderAsync(db, aysel, admin, cancellationToken);
        await EnsureAyselReviewAndRepliesAsync(db, aysel, admin, cancellationToken);
        await EnsureBaselineAuditLogAsync(db, superAdmin, cancellationToken);

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("DemoDataSeeder verified sample data for {CustomerEmail}.", aysel.Email);
    }

    private static async Task EnsureAyselProfileAndAddressAsync(
        BrasaDbContext db,
        ApplicationUser aysel,
        CancellationToken cancellationToken)
    {
        CustomerProfile? profile = await db.CustomerProfiles
            .FirstOrDefaultAsync(p => p.UserId == aysel.Id, cancellationToken);

        if (profile is null)
        {
            profile = new CustomerProfile
            {
                UserId = aysel.Id,
                Phone = "+994501112233",
                DefaultLanguage = Language.En,
                MarketingOptIn = true,
                Notes = "Prefers medium-rare wood-fired cuts and window banquette seating."
            };
            db.CustomerProfiles.Add(profile);
            await db.SaveChangesAsync(cancellationToken);
        }

        if (!await db.CustomerAddresses.AnyAsync(a => a.CustomerProfileId == profile.Id, cancellationToken))
        {
            db.CustomerAddresses.Add(new CustomerAddress
            {
                CustomerProfileId = profile.Id,
                Label = "Home",
                Line1 = "42 Ember Promenade, Suite 4B",
                Line2 = "North Quarter",
                Instructions = "Call lobby concierge on arrival.",
                Latitude = 40.377700m,
                Longitude = 49.892000m,
                IsDefault = true
            });
            await db.SaveChangesAsync(cancellationToken);
        }
    }

    private static async Task EnsureAyselReservationsAsync(
        BrasaDbContext db,
        ApplicationUser aysel,
        CancellationToken cancellationToken)
    {
        Reservation? upcoming = await db.Reservations
            .FirstOrDefaultAsync(r => r.Code == "BR-AYSEL1", cancellationToken);

        if (upcoming is null)
        {
            db.Reservations.Add(new Reservation
            {
                Code = "BR-AYSEL1",
                TableId = 4, // T1 (MainHall, 2 seats)
                Date = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(3)),
                TimeSlot = new TimeSpan(19, 30, 0),
                Guests = 2,
                Area = DiningArea.MainHall,
                IsPrivateDining = false,
                IsCounterTasting = false,
                TastingPriceUsd = 0m,
                TastingPriceAzn = 0m,
                GuestName = aysel.FullName,
                Contact = aysel.Email!,
                Occasion = "Anniversary dinner",
                Requests = "Window banquette if available.",
                Status = ReservationStatus.Confirmed,
                Language = Language.En,
                CustomerUserId = aysel.Id,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            });
        }
        else if (upcoming.CustomerUserId != aysel.Id)
        {
            upcoming.CustomerUserId = aysel.Id;
        }

        Reservation? cancelled = await db.Reservations
            .FirstOrDefaultAsync(r => r.Code == "BR-AYSEL2", cancellationToken);

        if (cancelled is null)
        {
            db.Reservations.Add(new Reservation
            {
                Code = "BR-AYSEL2",
                TableId = 16, // P3 (Terrace, 4 seats)
                Date = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)),
                TimeSlot = new TimeSpan(20, 0, 0),
                Guests = 4,
                Area = DiningArea.Terrace,
                IsPrivateDining = false,
                IsCounterTasting = false,
                TastingPriceUsd = 0m,
                TastingPriceAzn = 0m,
                GuestName = aysel.FullName,
                Contact = aysel.Email!,
                Status = ReservationStatus.Cancelled,
                Language = Language.En,
                CustomerUserId = aysel.Id,
                CancelledAtUtc = DateTime.UtcNow.AddDays(-1),
                CancelReason = "Shifted evening plans to the later booking.",
                CancelledByUserId = aysel.Id,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            });
        }
        else if (cancelled.CustomerUserId != aysel.Id)
        {
            cancelled.CustomerUserId = aysel.Id;
            cancelled.CancelledAtUtc ??= DateTime.UtcNow.AddDays(-1);
            cancelled.CancelReason ??= "Shifted evening plans to the later booking.";
            cancelled.CancelledByUserId ??= aysel.Id;
        }
    }

    private static async Task EnsureAyselDeliveredOrderAsync(
        BrasaDbContext db,
        ApplicationUser aysel,
        ApplicationUser admin,
        CancellationToken cancellationToken)
    {
        Order? existingOrder = await db.Orders
            .FirstOrDefaultAsync(o => o.OrderNumber == "BR-904210", cancellationToken);

        if (existingOrder is not null)
        {
            if (existingOrder.CustomerUserId != aysel.Id)
            {
                existingOrder.CustomerUserId = aysel.Id;
            }

            return;
        }

        DateTime placedUtc = DateTime.UtcNow.AddDays(-5);
        db.Orders.Add(new Order
        {
            OrderNumber = "BR-904210",
            OrderType = OrderType.Delivery,
            Status = OrderStatus.Delivered,
            Language = Language.En,
            CustomerName = aysel.FullName,
            CustomerPhone = "+994501112233",
            CustomerEmail = aysel.Email,
            DeliveryAddress = "42 Ember Promenade, Suite 4B",
            DeliveryNotes = "Leave with lobby concierge.",
            TipPercent = 10,
            SubtotalUsd = 38.00m,
            SubtotalAzn = 64.00m,
            DeliveryFeeUsd = 4.00m,
            DeliveryFeeAzn = 7.00m,
            TipUsd = 3.80m,
            TipAzn = 6.40m,
            TotalUsd = 45.80m,
            TotalAzn = 77.40m,
            EstimatedMinutes = 40,
            CustomerUserId = aysel.Id,
            CreatedAtUtc = placedUtc,
            Items =
            {
                new OrderItem
                {
                    MenuItemId = 1,
                    IsGiftCard = false,
                    ItemNameEn = "Burrata & charred tomato",
                    ItemNameAz = "Burrata və közdə pomidor",
                    Quantity = 1,
                    UnitPriceUsd = 16.00m,
                    UnitPriceAzn = 27.00m,
                    OptionsUnitPriceUsd = 0m,
                    OptionsUnitPriceAzn = 0m,
                    LineTotalUsd = 16.00m,
                    LineTotalAzn = 27.00m
                },
                new OrderItem
                {
                    MenuItemId = 2,
                    IsGiftCard = false,
                    ItemNameEn = "Grilled octopus",
                    ItemNameAz = "Közdə qızardılmış səkkizayaq",
                    Quantity = 1,
                    UnitPriceUsd = 22.00m,
                    UnitPriceAzn = 37.00m,
                    OptionsUnitPriceUsd = 0m,
                    OptionsUnitPriceAzn = 0m,
                    LineTotalUsd = 22.00m,
                    LineTotalAzn = 37.00m
                }
            },
            StatusHistory =
            {
                new OrderStatusHistory
                {
                    Status = OrderStatus.Received,
                    ChangedAtUtc = placedUtc,
                    ChangedBy = aysel.Email,
                    NoteEn = "Order placed online.",
                    NoteAz = "Sifariş onlayn qəbul edildi."
                },
                new OrderStatusHistory
                {
                    Status = OrderStatus.OnTheFire,
                    ChangedAtUtc = placedUtc.AddMinutes(8),
                    ChangedBy = admin.UserName,
                    NoteEn = "On the oak hearth.",
                    NoteAz = "Palıd közündə hazırlanır."
                },
                new OrderStatusHistory
                {
                    Status = OrderStatus.OnTheWay,
                    ChangedAtUtc = placedUtc.AddMinutes(26),
                    ChangedBy = admin.UserName,
                    NoteEn = "Courier departed BRASA.",
                    NoteAz = "Kuryer yola çıxdı."
                },
                new OrderStatusHistory
                {
                    Status = OrderStatus.Delivered,
                    ChangedAtUtc = placedUtc.AddMinutes(41),
                    ChangedBy = admin.UserName,
                    NoteEn = "Delivered to concierge.",
                    NoteAz = "Təhvil verildi."
                }
            }
        });
    }

    private static async Task EnsureAyselReviewAndRepliesAsync(
        BrasaDbContext db,
        ApplicationUser aysel,
        ApplicationUser admin,
        CancellationToken cancellationToken)
    {
        Review? ayselReview = await db.Reviews
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(r => r.CustomerUserId == aysel.Id, cancellationToken);

        if (ayselReview is null)
        {
            ayselReview = new Review
            {
                AuthorName = aysel.FullName,
                Rating = 5,
                Comment = "Wood-fired octopus and charred tomato burrata arrived hot with balanced oak smoke.",
                CommentEn = "Wood-fired octopus and charred tomato burrata arrived hot with balanced oak smoke.",
                CommentAz = "Odun közündə səkkizayaq və burrata isti, balanslı palıd tüstüsü dadı ilə təqdim edildi.",
                VisitDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-5)),
                Status = ReviewStatus.Approved,
                Language = Language.En,
                IsFeatured = true,
                CustomerUserId = aysel.Id,
                CreatedAtUtc = SeedConstants.CreatedAtUtc
            };
            db.Reviews.Add(ayselReview);
            await db.SaveChangesAsync(cancellationToken);
        }

        if (!await db.ReviewReplies.IgnoreQueryFilters().AnyAsync(rr => rr.ReviewId == ayselReview.Id, cancellationToken))
        {
            db.ReviewReplies.AddRange(
                new ReviewReply
                {
                    ReviewId = ayselReview.Id,
                    AuthorUserId = admin.Id,
                    AuthorRole = UserRoleNames.Admin,
                    IsOfficial = true,
                    Body = "Thank you for dining with BRASA, Aysel! Chef Kamran and the hearth brigade look forward to hosting you again soon.",
                    Status = ReviewStatus.Approved,
                    IsDeleted = false,
                    CreatedAtUtc = SeedConstants.CreatedAtUtc.AddHours(2)
                },
                new ReviewReply
                {
                    ReviewId = ayselReview.Id,
                    AuthorUserId = aysel.Id,
                    AuthorRole = UserRoleNames.Customer,
                    IsOfficial = false,
                    Body = "Thank you Chef Kamran — looking forward to trying the wood-fired Tomahawk on our next visit!",
                    Status = ReviewStatus.Pending,
                    IsDeleted = false,
                    CreatedAtUtc = SeedConstants.CreatedAtUtc.AddHours(5)
                });
        }
    }

    private static async Task EnsureBaselineAuditLogAsync(
        BrasaDbContext db,
        ApplicationUser superAdmin,
        CancellationToken cancellationToken)
    {
        if (await db.AuditLogs.AnyAsync(cancellationToken))
        {
            return;
        }

        db.AuditLogs.Add(new AuditLog
        {
            UserId = superAdmin.Id,
            UserName = superAdmin.UserName ?? "superadmin",
            Role = UserRoleNames.SuperAdmin,
            Action = "IdentityBaselineSeeded",
            EntityName = "ApplicationUser",
            EntityId = superAdmin.Id.ToString(),
            DetailsJson = "{\"seededRoles\":[\"SuperAdmin\",\"Admin\",\"Customer\"],\"seededUsers\":4}",
            Ip = "127.0.0.1",
            CreatedAtUtc = SeedConstants.CreatedAtUtc
        });
    }
}
