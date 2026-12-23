namespace DuchyOfThorns;

/// <summary>
/// A building with its upgrade levels; the first one is what gets built.
/// </summary>
[GlobalClass]
public partial class BuildingInfo : GameInfo
{
    [Export] public BuildingLevel[] Levels { get; set; } = [];
    /// <summary>What is sold inside, by the trader who lives there.</summary>
    [Export] public ShopInfo? Shop { get; set; }

    /// <summary>The first level whose trader sells something of this quality.</summary>
    public int LevelFor(int quality) => 1 + Math.Max(Array.FindIndex(Levels, level => level.GoodsQuality >= quality), 0);
}
