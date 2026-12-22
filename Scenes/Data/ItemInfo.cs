namespace DuchyOfThorns;

/// <summary>
/// An item the player can own. Weapons also have a scene and damage.
/// </summary>
[GlobalClass]
public partial class ItemInfo : GameInfo
{
    [Export] public ItemSlot Slot { get; set; }
    [Export(PropertyHint.Range, "1,5")] public int Quality { get; set; } = 1;
    [Export] public int Price { get; set; }
    /// <summary>The level needed in the class that uses this item.</summary>
    [Export] public int RequiredLevel { get; set; }
    /// <summary>Applied while the item is equipped.</summary>
    [Export] public StatModifier[] Modifiers { get; set; } = [];
    /// <summary>The mesh in Parts.glb (armour) or Weapons.glb (a shield) that is shown while it is worn. A weapon has it in its scene.</summary>
    [Export] public string Model { get; set; } = "";
    /// <summary>For a shield: the share of a hit from the front that it stops while the player blocks.</summary>
    [Export(PropertyHint.Range, "0,1")] public float Block { get; set; }
    [ExportGroup("Weapon")]
    [Export] public PackedScene? WeaponScene { get; set; }
    [Export] public float Damage { get; set; }
}
