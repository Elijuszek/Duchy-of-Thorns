namespace DuchyOfThorns;

[GlobalClass]
public partial class UnitInfo : Resource
{
    [Export] public TroopType Type { get; set; }
    [Export] public int TroopsLeft { get; set; }
    [Export] public Stats Stats { get; set; } = null!;
}