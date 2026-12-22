namespace DuchyOfThorns;

/// <summary>
/// One upgrade level of a building.
/// </summary>
[GlobalClass]
public partial class BuildingLevel : Resource
{
    /// <summary>Gold to reach this level.</summary>
    [Export] public int Cost { get; set; }
    /// <summary>The troops it keeps in the field during a wave.</summary>
    [Export] public UnitInfo[] Garrison { get; set; } = [];
    /// <summary>Applied to the player while the building has this level.</summary>
    [Export] public StatModifier[] Modifiers { get; set; } = [];
}
