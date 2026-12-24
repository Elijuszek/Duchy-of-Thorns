namespace DuchyOfThorns;

/// <summary>
/// What a level of a building gives everyone of one kind: other clothes, a better weapon and better stats. The building
/// points to the troop and never the other way round, because Godot can't load resources that point at each other.
/// </summary>
[GlobalClass]
public partial class TroopGear : Resource
{
    /// <summary>What it is called on the building screen, such as Steel.</summary>
    [Export] public string Name { get; set; } = "";
    [Export] public TroopInfo Troop { get; set; } = null!;
    /// <summary>The colour of the side and the coat still come from the troop itself.</summary>
    [Export] public TroopLook Look { get; set; } = null!;
    /// <summary>The mesh in Weapons.glb. Only the look: how it fights is in the scene and in <see cref="Stats"/>.</summary>
    [Export] public string Weapon { get; set; } = "";
    /// <summary>In place of those of the troop.</summary>
    [Export] public Stats Stats { get; set; } = null!;

    /// <summary>What damage is multiplied with. Everyone has one weapon, so the multipliers of the other kinds are 1.</summary>
    public float Damage => Stats.PhysicalDamage * Stats.RangedDamage * Stats.MagicDamage;
}
