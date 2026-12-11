// File: Data/Configurations/ReservationConfiguration.cs
using Brasa.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Brasa.Data.Configurations;

/// <summary>
/// Fluent configuration for <see cref="Reservation"/>.
/// </summary>
public class ReservationConfiguration : BaseEntityConfiguration<Reservation>
{
    /// <inheritdoc />
    protected override void ConfigureEntity(EntityTypeBuilder<Reservation> builder)
    {
        builder.ToTable("Reservations", t =>
        {
            t.HasCheckConstraint("CK_Reservations_Guests_Range", "[Guests] BETWEEN 1 AND 12");
            t.HasCheckConstraint("CK_Reservations_TastingPrice_NonNegative", "[TastingPriceUsd] >= 0 AND [TastingPriceAzn] >= 0");
        });

        builder.Property(r => r.Code)
            .IsRequired()
            .HasMaxLength(12);

        builder.Property(r => r.TableId)
            .IsRequired(false);

        builder.Property(r => r.Date)
            .HasColumnType("date")
            .IsRequired();

        builder.Property(r => r.TimeSlot)
            .HasColumnType("time")
            .IsRequired();

        builder.Property(r => r.Guests)
            .IsRequired();

        builder.Property(r => r.Area)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(r => r.IsPrivateDining)
            .IsRequired();

        builder.Property(r => r.IsCounterTasting)
            .IsRequired();

        builder.Property(r => r.TastingPriceUsd)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(r => r.TastingPriceAzn)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(r => r.GuestName)
            .IsRequired()
            .HasMaxLength(120);

        builder.Property(r => r.Contact)
            .IsRequired()
            .HasMaxLength(160);

        builder.Property(r => r.Occasion)
            .HasMaxLength(120);

        builder.Property(r => r.Requests)
            .HasMaxLength(600);

        builder.Property(r => r.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(r => r.Language)
            .HasConversion<string>()
            .HasMaxLength(8)
            .IsRequired();

        builder.Property(r => r.StaffNotes)
            .HasMaxLength(400);

        builder.Property(r => r.CustomerUserId)
            .IsRequired(false);

        builder.Property(r => r.CancelledAtUtc)
            .HasColumnType("datetime2(3)")
            .IsRequired(false);

        builder.Property(r => r.CancelReason)
            .HasMaxLength(400);

        builder.Property(r => r.CancelledByUserId)
            .IsRequired(false);

        // Restrict table deletion to preserve past and upcoming guest reservation records.
        builder.HasOne(r => r.Table)
            .WithMany(t => t.Reservations)
            .HasForeignKey(r => r.TableId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        // NoAction prevents SQL Server multiple cascade paths between two user FKs on Reservations.
        builder.HasOne(r => r.CustomerUser)
            .WithMany(u => u.Reservations)
            .HasForeignKey(r => r.CustomerUserId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(r => r.CancelledByUser)
            .WithMany()
            .HasForeignKey(r => r.CancelledByUserId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(r => r.Code)
            .IsUnique()
            .HasDatabaseName("IX_Reservations_Code");

        builder.HasIndex(r => r.CustomerUserId)
            .HasDatabaseName("IX_Reservations_CustomerUserId");

        // Prevent double-booking the same table/date/slot unless previous booking is Cancelled (or unassigned private dining).
        builder.HasIndex(r => new { r.TableId, r.Date, r.TimeSlot })
            .IsUnique()
            .HasFilter("[TableId] IS NOT NULL AND [Status] <> N'Cancelled'")
            .HasDatabaseName("IX_Reservations_Table_Date_TimeSlot_Active");

        builder.HasIndex(r => new { r.Date, r.TimeSlot, r.Status })
            .HasDatabaseName("IX_Reservations_Date_TimeSlot_Status");
    }
}
