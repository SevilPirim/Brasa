// File: Data/BrasaDbContext.cs
using System;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Data.Seed;
using Brasa.Domain.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Brasa.Data;

/// <summary>
/// Entity Framework Core database context for the BRASA restaurant platform with ASP.NET Core Identity.
/// </summary>
public class BrasaDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, int>
{
    /// <summary>
    /// Initializes a new instance of <see cref="BrasaDbContext"/>.
    /// </summary>
    public BrasaDbContext(DbContextOptions<BrasaDbContext> options)
        : base(options)
    {
    }

    /// <summary>Menu category sections.</summary>
    public DbSet<MenuCategory> MenuCategories => Set<MenuCategory>();

    /// <summary>Menu dishes and drinks.</summary>
    public DbSet<MenuItem> MenuItems => Set<MenuItem>();

    /// <summary>Reusable dish customization options.</summary>
    public DbSet<MenuItemOption> MenuItemOptions => Set<MenuItemOption>();

    /// <summary>Many-to-many links between dishes and options.</summary>
    public DbSet<MenuItemOptionLink> MenuItemOptionLinks => Set<MenuItemOptionLink>();

    /// <summary>Physical tables and counter seating groups.</summary>
    public DbSet<RestaurantTable> RestaurantTables => Set<RestaurantTable>();

    /// <summary>Guest table and chef's counter reservations.</summary>
    public DbSet<Reservation> Reservations => Set<Reservation>();

    /// <summary>Online delivery and pickup orders.</summary>
    public DbSet<Order> Orders => Set<Order>();

    /// <summary>Purchased order line-item snapshots.</summary>
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    /// <summary>Purchased order option snapshots.</summary>
    public DbSet<OrderItemOption> OrderItemOptions => Set<OrderItemOption>();

    /// <summary>Order status change history entries.</summary>
    public DbSet<OrderStatusHistory> OrderStatusHistories => Set<OrderStatusHistory>();

    /// <summary>Issued digital gift cards.</summary>
    public DbSet<GiftCard> GiftCards => Set<GiftCard>();

    /// <summary>Newsletter mailing-list subscribers.</summary>
    public DbSet<NewsletterSubscriber> NewsletterSubscribers => Set<NewsletterSubscriber>();

    /// <summary>About CMS content records.</summary>
    public DbSet<AboutSection> AboutSections => Set<AboutSection>();

    /// <summary>Statistic cards belonging to the About section.</summary>
    public DbSet<AboutStat> AboutStats => Set<AboutStat>();

    /// <summary>Moderated guest reviews.</summary>
    public DbSet<Review> Reviews => Set<Review>();

    /// <summary>Public contact inquiry messages.</summary>
    public DbSet<ContactMessage> ContactMessages => Set<ContactMessage>();

    /// <summary>Venue contact info, hours, and coordinates.</summary>
    public DbSet<RestaurantInfo> RestaurantInfos => Set<RestaurantInfo>();

    /// <summary>Configurable fee, threshold, and operational settings.</summary>
    public DbSet<AppSetting> AppSettings => Set<AppSetting>();

    /// <summary>Issued JWT refresh tokens for single-use rotation.</summary>
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    /// <summary>Customer dining profile preferences.</summary>
    public DbSet<CustomerProfile> CustomerProfiles => Set<CustomerProfile>();

    /// <summary>Saved customer delivery addresses.</summary>
    public DbSet<CustomerAddress> CustomerAddresses => Set<CustomerAddress>();

    /// <summary>Active and historical customer or guest shopping carts.</summary>
    public DbSet<Cart> Carts => Set<Cart>();

    /// <summary>Line items belonging to shopping carts.</summary>
    public DbSet<CartItem> CartItems => Set<CartItem>();

    /// <summary>Selected paid add-on options on cart items.</summary>
    public DbSet<CartItemOption> CartItemOptions => Set<CartItemOption>();

    /// <summary>Customer and official restaurant replies attached to reviews.</summary>
    public DbSet<ReviewReply> ReviewReplies => Set<ReviewReply>();

    /// <summary>Administrative and security audit log entries.</summary>
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    /// <summary>
    /// Configures SQL Server provider, migrations assembly, and transient fault resiliency for <see cref="BrasaDbContext"/>.
    /// </summary>
    public static void ConfigureSqlServer(DbContextOptionsBuilder optionsBuilder, string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new ArgumentException("SQL Server connection string cannot be null or whitespace.", nameof(connectionString));
        }

        optionsBuilder.UseSqlServer(connectionString, sqlOptions =>
        {
            sqlOptions.MigrationsAssembly(typeof(BrasaDbContext).Assembly.FullName);
            sqlOptions.EnableRetryOnFailure(
                maxRetryCount: 5,
                maxRetryDelay: TimeSpan.FromSeconds(10),
                errorNumbersToAdd: null);
            sqlOptions.CommandTimeout(30);
        });
    }

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BrasaDbContext).Assembly);

        MenuCategorySeed.Seed(modelBuilder);
        MenuItemOptionSeed.Seed(modelBuilder);
        MenuItemSeed.Seed(modelBuilder);
        MenuItemOptionLinkSeed.Seed(modelBuilder);
        RestaurantTableSeed.Seed(modelBuilder);
        RestaurantInfoSeed.Seed(modelBuilder);
        AppSettingSeed.Seed(modelBuilder);
        AboutSectionSeed.Seed(modelBuilder);
        AboutStatSeed.Seed(modelBuilder);
        ReviewSeed.Seed(modelBuilder);
        ContactMessageSeed.Seed(modelBuilder);
        NewsletterSubscriberSeed.Seed(modelBuilder);
    }

    /// <inheritdoc />
    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ApplyAuditAndSoftDeleteTimestamps();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    /// <inheritdoc />
    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        ApplyAuditAndSoftDeleteTimestamps();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void ApplyAuditAndSoftDeleteTimestamps()
    {
        DateTime utcNow = DateTime.UtcNow;

        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                if (entry.Entity.CreatedAtUtc == default)
                {
                    entry.Entity.CreatedAtUtc = utcNow;
                }
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Property(e => e.CreatedAtUtc).IsModified = false;
                entry.Entity.UpdatedAtUtc = utcNow;
            }
        }

        foreach (var entry in ChangeTracker.Entries<ISoftDeletable>())
        {
            if (entry.State is EntityState.Added or EntityState.Modified)
            {
                if (entry.Entity.IsDeleted && entry.Entity.DeletedAtUtc is null)
                {
                    entry.Entity.DeletedAtUtc = utcNow;
                }
                else if (!entry.Entity.IsDeleted && entry.Entity.DeletedAtUtc is not null)
                {
                    entry.Entity.DeletedAtUtc = null;
                }
            }
        }

        foreach (var entry in ChangeTracker.Entries<Cart>())
        {
            if (entry.State is EntityState.Added or EntityState.Modified)
            {
                entry.Entity.UpdatedAtUtc = utcNow;
            }
        }

        foreach (var entry in ChangeTracker.Entries<ReviewReply>())
        {
            if (entry.State == EntityState.Added && entry.Entity.CreatedAtUtc == default)
            {
                entry.Entity.CreatedAtUtc = utcNow;
            }
        }
    }
}
