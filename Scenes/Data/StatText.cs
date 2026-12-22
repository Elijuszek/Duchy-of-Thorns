using System.Collections.Generic;

namespace DuchyOfThorns;

/// <summary>
/// Stats and numbers as the player reads them, in info popups.
/// </summary>
public static class StatText
{
    /// <summary>What modifiers do when they count a number of times.</summary>
    public static IEnumerable<(string Name, string Value)> Describe(StatModifier[] modifiers, int times) =>
        modifiers.Select(modifier => (NameOf(modifier.Stat), WithSign(modifier, times)));

    /// <summary>Such as 35%, from 0.35.</summary>
    public static string Percent(float share) => string.Create(CultureInfo.InvariantCulture, $"{share * 100:0.#}%");
    public static string Number(float value) => value.ToString("0.#", CultureInfo.InvariantCulture);
    public static string Seconds(float value) => $"{Number(value)} s";

    public static string WithSign(StatModifier modifier, int times = 1)
    {
        float amount = modifier.Amount * times;
        string text = modifier.IsPercentage ? Percent(amount / 100) : IsShare(modifier.Stat) ? Percent(amount) : Number(amount);
        return amount > 0 ? $"+{text}" : text;
    }

    /// <summary>The value of a stat, such as 120 health or 110% damage.</summary>
    public static string Total(StatType stat, float value) => IsShare(stat) ? Percent(value) : Number(value);

    /// <summary>True when a player wants as little of a stat as possible.</summary>
    public static bool IsBetterLow(StatType stat) => stat is StatType.AIM_SPREAD or StatType.COOLDOWN;

    /// <summary>True for stats where 1 means all, always or normal.</summary>
    private static bool IsShare(StatType stat) => stat is not (StatType.MAX_HEALTH or StatType.ARMOUR or StatType.MAGIC_RESISTANCE
        or StatType.SPEED or StatType.MAX_MANA or StatType.MANA_REGENERATION or StatType.HEALTH_REGENERATION);

    public static string NameOf(StatType stat) => stat switch
    {
        StatType.MAX_HEALTH => "Health",
        StatType.ARMOUR => "Armour",
        StatType.MAGIC_RESISTANCE => "Magic resistance",
        StatType.SPEED => "Walking speed",
        StatType.PHYSICAL_DAMAGE => "Melee damage",
        StatType.RANGED_DAMAGE => "Arrow damage",
        StatType.MAGIC_DAMAGE => "Magic damage",
        StatType.MAX_MANA => "Mana",
        StatType.MANA_REGENERATION => "Mana per second",
        StatType.SWING_SPEED => "Swing speed",
        StatType.DRAW_SPEED => "Reload speed",
        StatType.CAST_SPEED => "Cast speed",
        StatType.MELEE_CRITICAL => "Critical melee hits",
        StatType.RANGED_CRITICAL => "Critical arrows",
        StatType.CRITICAL_DAMAGE => "Critical damage",
        StatType.LIFE_STEAL => "Melee damage as health",
        StatType.SHIELD_STRENGTH => "Stopped by the shield",
        StatType.BLOCKING_SPEED => "Speed while blocking",
        StatType.AIM_SPREAD => "Spread after aiming",
        StatType.AIM_SPEED => "Aiming speed",
        StatType.ARROW_SPEED => "Arrow speed",
        StatType.SPELL_SPEED => "Spell speed",
        StatType.ARROW_RANGE => "Arrow range",
        StatType.ARROW_SAVING => "Arrows saved",
        StatType.SPELL_SIZE => "Spell size",
        StatType.COOLDOWN => "Cooldowns",
        StatType.STUN_DURATION => "Stun time",
        StatType.FREE_SKILL => "Free skills",
        StatType.HEALTH_REGENERATION => "Health per second",
        StatType.FIST_DAMAGE => "Fist damage",
        StatType.POTION_STRENGTH => "Health from potions",
        StatType.GOLD_FOUND => "Gold found",
        StatType.EXPERIENCE_GAIN => "Experience",
        StatType.THORNS => "Melee damage returned",
        _ => throw new ArgumentOutOfRangeException(nameof(stat), stat, null),
    };
}
