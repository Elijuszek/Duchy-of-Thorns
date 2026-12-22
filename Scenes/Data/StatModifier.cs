namespace DuchyOfThorns;

/// <summary>
/// A change to one stat, given by a skill, an item or a building.
/// </summary>
[GlobalClass]
public partial class StatModifier : Resource
{
    [Export] public StatType Stat { get; set; }
    [Export] public float Amount { get; set; }
    /// <summary>When true, an amount of 10 means +10% instead of +10.</summary>
    [Export] public bool IsPercentage { get; set; }
}
