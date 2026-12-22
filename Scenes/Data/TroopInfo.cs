namespace DuchyOfThorns;

/// <summary>
/// A kind of troop, on either side.
/// </summary>
[GlobalClass]
public partial class TroopInfo : GameInfo
{
    /// <summary>The same team as in its scene.</summary>
    [Export] public Team Team { get; set; }
    [Export] public PackedScene Scene { get; set; } = null!;
    [Export] public TroopLook Look { get; set; } = null!;
    [Export] public Stats Stats { get; set; } = null!;
    /// <summary>Gold dropped when it dies.</summary>
    [Export] public int Gold { get; set; }
    /// <summary>For the player, by the share of its health they take off themselves.</summary>
    [Export] public int Experience { get; set; }
}
