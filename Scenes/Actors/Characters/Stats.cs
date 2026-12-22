namespace DuchyOfThorns;

/// <summary>
/// The base values of a character. The resource is shared and never changed while playing:
/// <see cref="CharacterStats"/> adds the modifiers and keeps the current health.
/// </summary>
[GlobalClass]
public partial class Stats : Resource
{
    [Export] public float MaxHealth { get; set; } = 100;
    /// <summary>Against physical and ranged damage. 25 takes off a fifth, 100 takes off half.</summary>
    [Export] public float Armour { get; set; } = 25;
    /// <summary>Against magic damage, on the same scale as armour.</summary>
    [Export] public float MagicResistance { get; set; }
    /// <summary>Pixels per second.</summary>
    [Export] public float Speed { get; set; } = 100;
    [Export] public float MaxMana { get; set; }
    /// <summary>Mana per second.</summary>
    [Export] public float ManaRegeneration { get; set; }
    [ExportGroup("Damage multipliers")]
    [Export] public float PhysicalDamage { get; set; } = 1;
    [Export] public float RangedDamage { get; set; } = 1;
    [Export] public float MagicDamage { get; set; } = 1;

    public float Get(StatType stat) => stat switch
    {
        StatType.MAX_HEALTH => MaxHealth,
        StatType.ARMOUR => Armour,
        StatType.MAGIC_RESISTANCE => MagicResistance,
        StatType.SPEED => Speed,
        StatType.PHYSICAL_DAMAGE => PhysicalDamage,
        StatType.RANGED_DAMAGE => RangedDamage,
        StatType.MAGIC_DAMAGE => MagicDamage,
        StatType.MAX_MANA => MaxMana,
        StatType.MANA_REGENERATION => ManaRegeneration,
        _ => throw new ArgumentOutOfRangeException(nameof(stat), stat, null),
    };
}
