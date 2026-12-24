namespace DuchyOfThorns;

/// <summary>
/// One upgrade level of a building, or of the walls: how it looks, what it costs and what it gives.
/// </summary>
[GlobalClass]
public partial class BuildingLevel : Resource
{
    /// <summary>What it is now, such as Timber forge.</summary>
    [Export] public string Name { get; set; } = "";
    /// <summary>Gold to reach this level.</summary>
    [Export] public int Cost { get; set; }
    /// <summary>How big the city must be first.</summary>
    [Export] public CityStage Stage { get; set; } = CityStage.CAMP;
    /// <summary>
    /// The files of what stands there. A plot shows one of them, so that not every house looks the same; the walls use
    /// all of them, one for each <see cref="WallShape"/>. They are paths, so levels that aren't built take no memory.
    /// </summary>
    [Export] public string[] Scenes { get; set; } = [];
    /// <summary>The file with the picture on the building screen.</summary>
    [Export(PropertyHint.File, "*.png")] public string Picture { get; set; } = "";
    /// <summary>The troops it keeps in the field during a wave.</summary>
    [Export] public UnitInfo[] Garrison { get; set; } = [];
    /// <summary>What troops of the city wear while the building has this level, wherever they come from.</summary>
    [Export] public TroopGear[] Gear { get; set; } = [];
    /// <summary>Applied to the player while the building has this level.</summary>
    [Export] public StatModifier[] Modifiers { get; set; } = [];
    /// <summary>Gold after every wave, won or lost.</summary>
    [Export] public int Income { get; set; }
    /// <summary>The best quality its trader sells, from 1 to 5.</summary>
    [Export] public int GoodsQuality { get; set; }
    /// <summary>People who come to live in the city.</summary>
    [Export] public int Villagers { get; set; }
    /// <summary>What one piece of wall or one gate can take before it breaks.</summary>
    [Export] public float Health { get; set; }
}
