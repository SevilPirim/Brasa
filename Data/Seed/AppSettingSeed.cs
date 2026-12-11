// File: Data/Seed/AppSettingSeed.cs
using Brasa.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Brasa.Data.Seed;

/// <summary>
/// Seeds operational thresholds, delivery fees, tipping presets, and booking rules.
/// </summary>
public static class AppSettingSeed
{
    /// <summary>
    /// Applies fixed <see cref="AppSetting"/> seed rows to the EF Core model builder.
    /// </summary>
    public static void Seed(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AppSetting>().HasData(
            Create(1, "DeliveryMinUsd", "20", "decimal", "Minimum delivery order subtotal in USD.", "Çatdırılma üçün minimum sifariş məbləği (USD)."),
            Create(2, "DeliveryMinAzn", "35", "decimal", "Minimum delivery order subtotal in AZN.", "Çatdırılma üçün minimum sifariş məbləği (AZN)."),
            Create(3, "FreeDeliveryUsd", "60", "decimal", "Order subtotal threshold for free delivery in USD.", "Pulsuz çatdırılma üçün minimum sifariş məbləği (USD)."),
            Create(4, "FreeDeliveryAzn", "100", "decimal", "Order subtotal threshold for free delivery in AZN.", "Pulsuz çatdırılma üçün minimum sifariş məbləği (AZN)."),
            Create(5, "DeliveryFeeUsd", "4", "decimal", "Standard delivery fee in USD.", "Standart çatdırılma haqqı (USD)."),
            Create(6, "DeliveryFeeAzn", "7", "decimal", "Standard delivery fee in AZN.", "Standart çatdırılma haqqı (AZN)."),
            Create(7, "TipOptions", "0,10,15", "string", "Supported checkout tip percentage presets.", "Ödəniş zamanı seçilə bilən bəxşiş faizləri."),
            Create(8, "CounterPriceUsd", "85", "decimal", "Chef's counter 7-course tasting price per guest in USD.", "Aşpaz tezgahında 7 mərhələli dadım menyusunun qonaq başı qiyməti (USD)."),
            Create(9, "CounterPriceAzn", "145", "decimal", "Chef's counter 7-course tasting price per guest in AZN.", "Aşpaz tezgahında 7 mərhələli dadım menyusunun qonaq başı qiyməti (AZN)."),
            Create(10, "GiftCardUsd", "50", "decimal", "Standard digital gift card denomination in USD.", "Standart rəqəmsal hədiyyə kartı məbləği (USD)."),
            Create(11, "GiftCardAzn", "85", "decimal", "Standard digital gift card denomination in AZN.", "Standart rəqəmsal hədiyyə kartı məbləği (AZN)."),
            Create(12, "BookingDaysAhead", "14", "int", "Maximum days in advance guests can book a table.", "Masaların öncədən rezervasiya edilə biləcəyi maksimum gün sayı."),
            Create(13, "SlotStep", "30", "int", "Reservation time-slot interval in minutes.", "Rezervasiya saat aralıqlarının dəqiqə addımı."),
            Create(14, "PrivateDiningMinGuests", "9", "int", "Minimum party size triggering private dining confirmation.", "Fərdi zal təsdiqi tələb edən minimum qonaq sayı."),
            Create(15, "DeliveryEtaMinutes", "40", "int", "Baseline estimated delivery duration in minutes.", "Təxmini çatdırılma müddəti (dəqiqə)."),
            Create(16, "CancelWindowHours", "2", "int", "Minimum hours before reservation time during which customers can self-cancel.", "Müştərilərin rezervasiyanı sərbəst ləğv edə bilməsi üçün əvvəlcədən minimum saat həddi."),
            Create(17, "ModerateCustomerReplies", "true", "bool", "Whether customer review replies require staff moderation before public display.", "Müştəri rəy cavablarının dərcdən əvvəl moderator təsdiqi tələb edib-etməməsi."),
            Create(18, "PrivateDiningCancelWindowHours", "24", "int", "Minimum hours before private dining reservation during which self-cancellation is allowed.", "Fərdi zal rezervasiyasının sərbəst ləğvi üçün əvvəlcədən minimum saat həddi."));
    }

    private static AppSetting Create(
        int id,
        string key,
        string value,
        string valueType,
        string descriptionEn,
        string descriptionAz) => new()
        {
            Id = id,
            Key = key,
            Value = value,
            ValueType = valueType,
            DescriptionEn = descriptionEn,
            DescriptionAz = descriptionAz,
            CreatedAtUtc = SeedConstants.CreatedAtUtc
        };
}
