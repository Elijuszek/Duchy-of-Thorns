using System.Collections.Generic;

namespace DuchyOfThorns;

/// <summary>
/// The stats of one living character: base values, plus the modifiers of its skills, items and
/// buildings, plus its current health and mana. Every stat and every hit is calculated here and nowhere else.
/// </summary>
public sealed class CharacterStats
{
    private static readonly StatType[] AllStats = Enum.GetValues<StatType>();

    /// <summary>Raised when a stat may have changed, but not for damage or healing.</summary>
    public event Action? Changed;

    private readonly Dictionary<object, (StatModifier[] Modifiers, int Times)> sources = [];
    /// <summary>The final values, indexed by <see cref="StatType"/>. Only recalculated when something changes.</summary>
    private readonly float[] values = new float[AllStats.Length];
    private Stats? baseStats;

    public float this[StatType stat] => values[(int)stat];
    /// <summary>The value before skills, items and buildings.</summary>
    public float BaseOf(StatType stat) => baseStats!.Get(stat);
    public float MaxHealth => this[StatType.MAX_HEALTH];
    public float Speed => this[StatType.SPEED];
    public float Health { get; private set; }
    public float MaxMana => this[StatType.MAX_MANA];
    public float Mana { get; private set; }
    /// <summary>Damage a magic shield still takes before the health does.</summary>
    public float Shield { get; set; }

    /// <summary>Starts over with new base values, no modifiers, and full health and mana.</summary>
    public void Reset(Stats newBaseStats)
    {
        baseStats = newBaseStats;
        sources.Clear();
        Recalculate();
        Health = MaxHealth;
        Mana = MaxMana;
        Shield = 0;
    }

    /// <summary>Replaces the base values and keeps the modifiers.</summary>
    public void SetBase(Stats newBaseStats)
    {
        baseStats = newBaseStats;
        Recalculate();
    }

    /// <summary>
    /// Sets the modifiers that come from <paramref name="source"/> (an item slot, a skill, a building),
    /// replacing its earlier ones. They count <paramref name="times"/> times, such as once per skill level.
    /// </summary>
    public void SetModifiers(object source, StatModifier[] modifiers, int times = 1)
    {
        if (modifiers.Length == 0 || times <= 0)
        {
            sources.Remove(source);
        }
        else
        {
            sources[source] = (modifiers, times);
        }
        Recalculate();
    }

    public void SetHealth(float health) => Health = Mathf.Clamp(health, 0, MaxHealth);

    public void SetMana(float mana) => Mana = Mathf.Clamp(mana, 0, MaxMana);

    /// <summary>The mana that comes back by itself.</summary>
    public void RegenerateMana(float seconds) => SetMana(Mana + this[StatType.MANA_REGENERATION] * seconds);

    /// <summary>The health that comes back by itself.</summary>
    public void RegenerateHealth(float seconds) => SetHealth(Health + this[StatType.HEALTH_REGENERATION] * seconds);

    /// <summary>The damage this character deals with an attack of <paramref name="amount"/>.</summary>
    public float ScaleDamage(float amount, DamageType type) => amount * this[type switch
    {
        DamageType.PHYSICAL => StatType.PHYSICAL_DAMAGE,
        DamageType.RANGED => StatType.RANGED_DAMAGE,
        _ => StatType.MAGIC_DAMAGE,
    }];

    /// <summary>How fast attacks of a kind are; 1 is the normal speed of the weapon.</summary>
    public float AttackSpeed(DamageType type) => this[type switch
    {
        DamageType.PHYSICAL => StatType.SWING_SPEED,
        DamageType.RANGED => StatType.DRAW_SPEED,
        _ => StatType.CAST_SPEED,
    }];

    /// <summary>Whether a hit made now is a critical one. Magic never is.</summary>
    public bool RollCritical(DamageType type) => type switch
    {
        DamageType.PHYSICAL => Roll(StatType.MELEE_CRITICAL),
        DamageType.RANGED => Roll(StatType.RANGED_CRITICAL),
        _ => false,
    };

    /// <summary>True as often as a stat that is a chance says.</summary>
    public bool Roll(StatType chance) => Random.Shared.NextSingle() < this[chance];

    /// <summary>
    /// Takes a hit and returns the damage done, to the magic shield first and then to the health. Resistance takes off a percentage that never
    /// reaches 100, so weak hits always do something.
    /// </summary>
    public float TakeDamage(float amount, DamageType type)
    {
        float resistance = this[type == DamageType.MAGIC ? StatType.MAGIC_RESISTANCE : StatType.ARMOUR];
        float damage = amount * 100 / (100 + resistance);
        float absorbed = Mathf.Min(Shield, damage);
        Shield -= absorbed;
        SetHealth(Health - (damage - absorbed));
        return damage;
    }

    /// <summary>(base + flat modifiers) x (1 + percentages), so percentages add up instead of multiplying each other.</summary>
    private void Recalculate()
    {
        foreach (StatType stat in AllStats)
        {
            float flat = 0;
            float percent = 0;
            foreach ((StatModifier[] modifiers, int times) in sources.Values)
            {
                foreach (StatModifier modifier in modifiers)
                {
                    if (modifier.Stat != stat)
                    {
                        continue;
                    }
                    if (modifier.IsPercentage)
                    {
                        percent += modifier.Amount * times;
                    }
                    else
                    {
                        flat += modifier.Amount * times;
                    }
                }
            }
            values[(int)stat] = Mathf.Max((baseStats!.Get(stat) + flat) * (1 + percent / 100), stat == StatType.MAX_HEALTH ? 1 : 0);
        }
        SetHealth(Health);
        SetMana(Mana);
        Changed?.Invoke();
    }
}
