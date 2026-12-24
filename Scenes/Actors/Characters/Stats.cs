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

    /// <summary>The multiplier for damage of a kind.</summary>
    public static StatType DamageOf(DamageType type) => type switch
    {
        DamageType.PHYSICAL => StatType.PHYSICAL_DAMAGE,
        DamageType.RANGED => StatType.RANGED_DAMAGE,
        _ => StatType.MAGIC_DAMAGE,
    };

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
        _ => ForEveryone(stat),
    };

    /// <summary>The base value of a stat that is the same for everyone. Only skills and items change these.</summary>
    public static float ForEveryone(StatType stat) => stat switch
    {
        StatType.CRITICAL_DAMAGE => 1.5f,
        StatType.BLOCKING_SPEED => 0.5f,
        StatType.SWING_SPEED or StatType.DRAW_SPEED or StatType.CAST_SPEED or StatType.AIM_SPREAD or StatType.AIM_SPEED
            or StatType.ARROW_SPEED or StatType.SPELL_SPEED or StatType.ARROW_RANGE or StatType.SPELL_SIZE or StatType.COOLDOWN
            or StatType.STUN_DURATION or StatType.FIST_DAMAGE or StatType.POTION_STRENGTH or StatType.GOLD_FOUND
            or StatType.EXPERIENCE_GAIN or StatType.MELEE_TARGETS => 1,
        StatType.MELEE_CRITICAL or StatType.RANGED_CRITICAL or StatType.LIFE_STEAL or StatType.SHIELD_STRENGTH
            or StatType.ARROW_SAVING or StatType.FREE_SKILL or StatType.HEALTH_REGENERATION or StatType.THORNS => 0,
        _ => throw new ArgumentOutOfRangeException(nameof(stat), stat, null),
    };
}
