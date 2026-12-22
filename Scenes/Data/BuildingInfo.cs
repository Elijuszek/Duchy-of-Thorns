namespace DuchyOfThorns;

/// <summary>
/// A building with its upgrade levels; the first one is what gets built.
/// </summary>
[GlobalClass]
public partial class BuildingInfo : GameInfo
{
    [Export] public BuildingLevel[] Levels { get; set; } = [];
}
