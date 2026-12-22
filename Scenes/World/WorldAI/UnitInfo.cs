namespace DuchyOfThorns;

/// <summary>
/// A number of troops of one kind, in a wave or a garrison.
/// </summary>
[GlobalClass]
public partial class UnitInfo : Resource
{
    [Export] public TroopInfo Troop { get; set; } = null!;
    [Export] public int Count { get; set; } = 1;
}
