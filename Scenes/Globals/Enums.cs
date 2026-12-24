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

/// <summary>How big the city is: the level of its main building.</summary>
public enum CityStage
{
    CAMP = 1,
    VILLAGE,
    TOWN,
    CITY
}

/// <summary>What a place in the city wall is for, in the order of the scenes of each level of the walls.</summary>
public enum WallShape
{
    /// <summary>From left to right.</summary>
    ACROSS,
    /// <summary>Away from the camera.</summary>
    ALONG,
    /// <summary>In a wall from left to right.</summary>
    GATE_ACROSS,
    GATE_ALONG,
    /// <summary>Where two walls meet and no tower stands.</summary>
    CORNER
}

/// <summary>The moments a track of <see cref="AmbientMusic"/> can be for. One track can suit more of them.</summary>
[Flags]
public enum AmbientMoods
{
    PEACEFUL_DAY = 1,
    PEACEFUL_NIGHT = 2,
    WAVE_DAY = 4,
    WAVE_NIGHT = 8
}

public enum TroopState
{
    NONE,

    PATROL,
    ENGAGE,
    ADVANCE,
    ATTACK,
    /// <summary>Stays where it is, on a tower, until an enemy comes in range.</summary>
    GUARD,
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

/// <summary>Why a weapon can't attack now.</summary>
public enum AttackProblem
{
    NO_ARROWS,
    NO_MANA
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
    MANA_REGENERATION,

    // Resource files save the number, so only add at the end.

    /// <summary>How fast melee weapons attack, and the same for bows and staffs.</summary>
    SWING_SPEED,
    DRAW_SPEED,
    CAST_SPEED,
    /// <summary>The chance of a critical hit, from 0 to 1.</summary>
    MELEE_CRITICAL,
    RANGED_CRITICAL,
    /// <summary>Times the damage of a normal hit.</summary>
    CRITICAL_DAMAGE,
    /// <summary>The share of melee damage that comes back as health.</summary>
    LIFE_STEAL,
    /// <summary>Added to the share of a hit that a shield stops.</summary>
    SHIELD_STRENGTH,
    /// <summary>Times the normal speed.</summary>
    BLOCKING_SPEED,
    /// <summary>How far a shot can go off target after aiming long enough.</summary>
    AIM_SPREAD,
    /// <summary>How fast the aim gets better.</summary>
    AIM_SPEED,
    ARROW_SPEED,
    SPELL_SPEED,
    ARROW_RANGE,
    /// <summary>The chance that an arrow isn't used up.</summary>
    ARROW_SAVING,
    SPELL_SIZE,
    /// <summary>Times the normal time before a skill can be used again.</summary>
    COOLDOWN,
    /// <summary>Of those this character stuns.</summary>
    STUN_DURATION,
    /// <summary>The chance that a skill takes no mana and doesn't have to cool down.</summary>
    FREE_SKILL,
    /// <summary>Per second.</summary>
    HEALTH_REGENERATION,
    FIST_DAMAGE,
    POTION_STRENGTH,
    GOLD_FOUND,
    EXPERIENCE_GAIN,
    /// <summary>The share of melee damage that is done back to the attacker.</summary>
    THORNS,
    /// <summary>How many enemies a swing can hit.</summary>
    MELEE_TARGETS
}

/// <summary>
/// Whose points a skill takes. One that belongs to more classes takes a point of each. The bits are in the
/// order of <see cref="DamageType"/>.
/// </summary>
[Flags]
public enum SkillBranch
{
    /// <summary>The middle of the tree.</summary>
    GENERAL = 0,
    WARRIOR = 1,
    RANGER = 2,
    MAGE = 4
}

/// <summary>In the order they lie in the bag, until the player moves them.</summary>
public enum ItemKind
{
    POTION,
    /// <summary>Something else that isn't worn, such as a book.</summary>
    OTHER,
    WEAPON,
    SHIELD,
    ARMOUR,
    RING,
    BOW,
    ARROWS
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
