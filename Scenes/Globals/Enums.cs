namespace DuchyOfThorns;
public enum Team
{
    PLAYER,
    ENEMY,
    NEUTRAL
}

/// <summary>The game goes round: peace, wave, result, and peace again.</summary>
public enum GamePhase
{
    PEACE,
    WAVE,
    /// <summary>The wave is over and its result is on the screen.</summary>
    RESULT
}

public enum TroopState
{
    NONE,

    PATROL,
    ENGAGE,
    ADVANCE,
    ATTACK,
    /// <summary>Out of the battle, while it falls and lies on the ground.</summary>
    DYING
}

public enum BaseCaptureOrder
{
    FIRST,
    LAST
}

public enum ProjectileType
{
    ARROW,
    FIRE_ARROW,
    FIRE_SPELL,
    BOLT,
    STUN_ARROW,
    STUN_SPELL
}

public enum LootType
{
    GOLD,
    SILVER,
    BRONZE
}

/// <summary>Also the class that deals it: warrior, ranger or mage. See <see cref="ClassInfo"/>.</summary>
public enum DamageType
{
    PHYSICAL,
    RANGED,
    MAGIC
}

public enum StatType
{
    MAX_HEALTH,
    ARMOUR,
    MAGIC_RESISTANCE,
    SPEED,
    PHYSICAL_DAMAGE,
    RANGED_DAMAGE,
    MAGIC_DAMAGE,
    MAX_MANA,
    /// <summary>Per second.</summary>
    MANA_REGENERATION
}

public enum ItemSlot
{
    /// <summary>Not worn, only carried, such as a potion.</summary>
    NONE,

    HEAD,
    SHOULDERS,
    CHEST,
    GLOVES,
    LEGS,
    BOOTS,
    RING,
    PRIMARY_WEAPON,
    SECONDARY_WEAPON
}
