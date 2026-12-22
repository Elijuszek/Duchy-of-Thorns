using System.Collections.Generic;

namespace DuchyOfThorns;

/// <summary>
/// The stats of one living character: base values, plus the modifiers of its skills, items and
/// buildings, plus its current health. Every stat and every hit is calculated here and nowhere else.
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
    public float MaxHealth => this[StatType.MAX_HEALTH];
    public float Speed => this[StatType.SPEED];
    public float Health { get; private set; }

    /// <summary>Starts over with new base values, no modifiers and full health.</summary>
    public void Reset(Stats newBaseStats)
    {
        baseStats = newBaseStats;
        sources.Clear();
        Recalculate();
        Health = MaxHealth;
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

    /// <summary>The damage this character deals with an attack of <paramref name="amount"/>.</summary>
    public float ScaleDamage(float amount, DamageType type) => amount * this[type switch
    {
        DamageType.PHYSICAL => StatType.PHYSICAL_DAMAGE,
        DamageType.RANGED => StatType.RANGED_DAMAGE,
        _ => StatType.MAGIC_DAMAGE,
    }];

    /// <summary>
    /// Takes a hit and returns the health lost. Resistance takes off a percentage that never
    /// reaches 100, so weak hits always do something.
    /// </summary>
    public float TakeDamage(float amount, DamageType type)
    {
        float resistance = this[type == DamageType.MAGIC ? StatType.MAGIC_RESISTANCE : StatType.ARMOUR];
        float damage = amount * 100 / (100 + resistance);
        SetHealth(Health - damage);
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
        Changed?.Invoke();
    }
}
