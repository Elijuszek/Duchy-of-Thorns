namespace DuchyOfThorns;

/// <summary>
/// Warrior, ranger or mage. The one chosen at the start gives the base stats and the first items. After that
/// the weapon in hand decides which class the player is, and so which skills are in the panel.
/// </summary>
[GlobalClass]
public partial class ClassInfo : GameInfo
{
    /// <summary>The damage its weapons deal.</summary>
    [Export] public DamageType Type { get; set; }
    /// <summary>The base stats of a player who starts as this class.</summary>
    [Export] public Stats Stats { get; set; } = null!;
    /// <summary>Worn at once, except for potions.</summary>
    [Export] public ItemInfo[] StartingItems { get; set; } = [];
    [Export] public int StartingArrows { get; set; }
    /// <summary>In the order of the panel. The basic attack is the weapon itself.</summary>
    [Export] public ActiveSkill[] Skills { get; set; } = [];
}
