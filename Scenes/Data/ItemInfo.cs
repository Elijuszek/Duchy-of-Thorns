namespace DuchyOfThorns;

/// <summary>
/// An item the player can own. Weapons also have a scene and damage, and potions what they give back.
/// </summary>
[GlobalClass]
public partial class ItemInfo : GameInfo
{
    [Export] public ItemSlot Slot { get; set; }
    [Export(PropertyHint.Range, "1,5")] public int Quality { get; set; } = 1;
    [Export] public int Price { get; set; }
    /// <summary>The class that uses this item; none for the common level.</summary>
    [Export] public SkillBranch Branch { get; set; }
    /// <summary>The level needed in that class, to buy it and to wear it.</summary>
    [Export] public int RequiredLevel { get; set; }
    /// <summary>Applied while the item is equipped.</summary>
    [Export] public StatModifier[] Modifiers { get; set; } = [];
    /// <summary>The mesh in Parts.glb (armour) or Weapons.glb (a shield) that is shown while it is worn. Without one, a weapon shows that of its scene.</summary>
    [Export] public string Model { get; set; } = "";
    /// <summary>For a shield: the share of a hit from the front that it stops while the player blocks.</summary>
    [Export(PropertyHint.Range, "0,1")] public float Block { get; set; }
    /// <summary>The most the player can carry; 0 for any number.</summary>
    [Export] public int MaxCount { get; set; }
    /// <summary>For a bundle of arrows. It goes into the quiver instead of the bag.</summary>
    [Export] public int Arrows { get; set; }
    [ExportGroup("Weapon")]
    [Export] public PackedScene? WeaponScene { get; set; }
    [Export] public float Damage { get; set; }
    /// <summary>What each normal shot of a staff takes.</summary>
    [Export] public float ManaCost { get; set; }
    [ExportGroup("Potion")]
    [Export] public float Health { get; set; }
    [Export] public float Mana { get; set; }

    private const float SellShare = 0.4f;

    public bool IsWeapon => WeaponScene is not null;
    public bool IsPotion => Health > 0 || Mana > 0;
    public ItemKind Kind => this switch
    {
        { IsPotion: true } => ItemKind.POTION,
        { Arrows: > 0 } => ItemKind.ARROWS,
        { IsWeapon: true } => Branch == SkillBranch.RANGER ? ItemKind.BOW : ItemKind.WEAPON,
        { Block: > 0 } => ItemKind.SHIELD,
        { Slot: ItemSlot.RING } => ItemKind.RING,
        { Slot: ItemSlot.NONE } => ItemKind.OTHER,
        _ => ItemKind.ARMOUR,
    };
    /// <summary>What a trader gives for it.</summary>
    public int SellPrice => Mathf.FloorToInt(Price * SellShare);

    /// <summary>A weapon fits in both hands' slots, so any two can be carried together.</summary>
    public bool Fits(ItemSlot slot) => slot != ItemSlot.NONE
        && (slot == Slot || (IsWeapon && slot is ItemSlot.PRIMARY_WEAPON or ItemSlot.SECONDARY_WEAPON));
}
