// File: Data/Seed/SeedConstants.cs
using System;

namespace Brasa.Data.Seed;

/// <summary>
/// Deterministic constants shared by EF Core <c>HasData</c> model seeds.
/// </summary>
internal static class SeedConstants
{
    /// <summary>
    /// Fixed UTC timestamp used for all seeded records to keep EF Core migrations deterministic.
    /// </summary>
    internal static readonly DateTime CreatedAtUtc = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
}
