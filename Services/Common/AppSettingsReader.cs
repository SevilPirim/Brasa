// File: Services/Common/AppSettingsReader.cs
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Brasa.Data;
using Microsoft.EntityFrameworkCore;

namespace Brasa.Services.Common;

/// <summary>
/// Strongly typed snapshot of operational fees, thresholds, and booking parameters stored in <c>AppSettings</c>.
/// </summary>
public sealed record BrasaOperationalSettings(
    decimal DeliveryMinUsd,
    decimal DeliveryMinAzn,
    decimal FreeDeliveryUsd,
    decimal FreeDeliveryAzn,
    decimal DeliveryFeeUsd,
    decimal DeliveryFeeAzn,
    IReadOnlyList<int> TipOptions,
    decimal CounterPriceUsd,
    decimal CounterPriceAzn,
    decimal GiftCardUsd,
    decimal GiftCardAzn,
    int BookingDaysAhead,
    int SlotStepMinutes,
    int PrivateDiningMinGuests,
    int DeliveryEtaMinutes,
    bool LiveOrderSimulationEnabled,
    int CancelWindowHours = 2,
    bool ModerateCustomerReplies = true,
    int PrivateDiningCancelWindowHours = 24);

/// <summary>
/// Loads operational thresholds from <see cref="BrasaDbContext"/> with safe defaults matching seeded values.
/// </summary>
public sealed class AppSettingsReader
{
    private readonly BrasaDbContext _db;

    /// <summary>
    /// Initializes a new <see cref="AppSettingsReader"/>.
    /// </summary>
    public AppSettingsReader(BrasaDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Reads current operational settings from the database with deterministic fallback defaults.
    /// </summary>
    public async Task<BrasaOperationalSettings> GetAsync(CancellationToken cancellationToken = default)
    {
        Dictionary<string, string> map = await _db.AppSettings
            .AsNoTracking()
            .ToDictionaryAsync(s => s.Key, s => s.Value, StringComparer.OrdinalIgnoreCase, cancellationToken);

        return new BrasaOperationalSettings(
            DeliveryMinUsd: ReadDecimal(map, "DeliveryMinUsd", 20m),
            DeliveryMinAzn: ReadDecimal(map, "DeliveryMinAzn", 35m),
            FreeDeliveryUsd: ReadDecimal(map, "FreeDeliveryUsd", 60m),
            FreeDeliveryAzn: ReadDecimal(map, "FreeDeliveryAzn", 100m),
            DeliveryFeeUsd: ReadDecimal(map, "DeliveryFeeUsd", 4m),
            DeliveryFeeAzn: ReadDecimal(map, "DeliveryFeeAzn", 7m),
            TipOptions: ReadTipOptions(map, "TipOptions", new[] { 0, 10, 15 }),
            CounterPriceUsd: ReadDecimal(map, "CounterPriceUsd", 85m),
            CounterPriceAzn: ReadDecimal(map, "CounterPriceAzn", 145m),
            GiftCardUsd: ReadDecimal(map, "GiftCardUsd", 50m),
            GiftCardAzn: ReadDecimal(map, "GiftCardAzn", 85m),
            BookingDaysAhead: ReadInt(map, "BookingDaysAhead", 14),
            SlotStepMinutes: ReadInt(map, "SlotStep", 30),
            PrivateDiningMinGuests: ReadInt(map, "PrivateDiningMinGuests", 9),
            DeliveryEtaMinutes: ReadInt(map, "DeliveryEtaMinutes", 40),
            LiveOrderSimulationEnabled: ReadBool(map, "LiveOrderSimulation", true),
            CancelWindowHours: ReadInt(map, "CancelWindowHours", 2),
            ModerateCustomerReplies: ReadBool(map, "ModerateCustomerReplies", true),
            PrivateDiningCancelWindowHours: ReadInt(map, "PrivateDiningCancelWindowHours", 24));
    }

    private static decimal ReadDecimal(IReadOnlyDictionary<string, string> map, string key, decimal fallback)
    {
        if (map.TryGetValue(key, out string? raw) &&
            decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal parsed))
        {
            return parsed;
        }

        return fallback;
    }

    private static int ReadInt(IReadOnlyDictionary<string, string> map, string key, int fallback)
    {
        if (map.TryGetValue(key, out string? raw) &&
            int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
        {
            return parsed;
        }

        return fallback;
    }

    private static bool ReadBool(IReadOnlyDictionary<string, string> map, string key, bool fallback)
    {
        if (map.TryGetValue(key, out string? raw) && bool.TryParse(raw, out bool parsed))
        {
            return parsed;
        }

        return fallback;
    }

    private static IReadOnlyList<int> ReadTipOptions(IReadOnlyDictionary<string, string> map, string key, int[] fallback)
    {
        if (!map.TryGetValue(key, out string? raw) || string.IsNullOrWhiteSpace(raw))
        {
            return fallback;
        }

        int[] parsed = raw
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(part => int.TryParse(part, NumberStyles.Integer, CultureInfo.InvariantCulture, out int val) ? val : -1)
            .Where(val => val >= 0)
            .Distinct()
            .ToArray();

        return parsed.Length > 0 ? parsed : fallback;
    }
}
