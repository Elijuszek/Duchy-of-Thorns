namespace DuchyOfThorns;

/// <summary>
/// Enemies that arrive together, from one road.
/// </summary>
[GlobalClass]
public partial class WaveGroup : Resource
{
    /// <summary>Spawned in this order.</summary>
    [Export] public UnitInfo[] Units { get; set; } = [];
    /// <summary>Seconds after the group before it; 0 is at the same time. It comes sooner when no enemies are left.</summary>
    [Export] public float Delay { get; set; }
}
