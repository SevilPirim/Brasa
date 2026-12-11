// File: Services/Background/OrderSimulationOptions.cs
namespace Brasa.Services.Background;

/// <summary>
/// Configuration options governing automatic live order status progression in the background worker.
/// </summary>
public sealed class OrderSimulationOptions
{
    /// <summary>Configuration section key in <c>appsettings.json</c>.</summary>
    public const string SectionName = "OrderSimulation";

    /// <summary>Enables or disables automatic order status advancement.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Interval in milliseconds between progression ticks (default 2200 ms).</summary>
    public int IntervalMs { get; set; } = 2200;

    /// <summary>Maximum number of orders advanced per worker tick.</summary>
    public int BatchSize { get; set; } = 25;
}
