namespace DuchyOfThorns;

/// <summary>How a weapon is held and used, which decides the animations of whoever holds it.</summary>
public enum WeaponStyle
{
    FISTS,
    /// <summary>Swords and axes.</summary>
    BLADE,
    SPEAR,
    BOW,
    STAFF
}

public enum Movement
{
    IDLE,
    WALK,
    /// <summary>A slow run with low feet, for who is only a little faster than walking.</summary>
    JOG,
    RUN
}

/// <summary>The clips in Skeleton.glb, and which ones belong to a weapon.</summary>
public static class CharacterAnimations
{
    public static readonly StringName Hit = "Hit";
    public static readonly StringName Stunned = "Stunned";
    public static readonly StringName Death = "Death";
    public static readonly StringName Block = "Block";
    public static readonly StringName Spin = "Spin";
    /// <summary>The legs of someone who walks while doing something else.</summary>
    public static readonly StringName Step = "Step";

    /// <summary>Indexed by <see cref="Movement"/>.</summary>
    private static readonly StringName[] oneHanded = ["Idle", "Walk", "Jog", "Run"];
    private static readonly StringName[] withPole = ["IdlePole", "WalkPole", "JogPole", "RunPole"];
    private static readonly StringName[] withBow = ["IdleBow", "WalkBow", "JogBow", "RunBow"];

    private static readonly StringName[] punches = ["PunchRight", "PunchLeft"];
    private static readonly StringName[] swings = ["SwordSwing", "SwordChop", "SwordBackhand"];
    private static readonly StringName[] thrusts = ["SpearThrust", "SpearHigh"];
    private static readonly StringName[] draws = ["BowDraw"];
    private static readonly StringName[] charges = ["StaffCharge"];
    private static readonly StringName loose = "BowLoose";
    private static readonly StringName cast = "StaffCast";

    public static StringName Of(WeaponStyle style, Movement movement) => (style switch
    {
        WeaponStyle.SPEAR or WeaponStyle.STAFF => withPole,
        WeaponStyle.BOW => withBow,
        _ => oneHanded,
    })[(int)movement];

    /// <summary>The attacks of a weapon, picked at random. Those of bows and staffs end aiming, until the shot.</summary>
    public static StringName[] AttacksOf(WeaponStyle style) => style switch
    {
        WeaponStyle.FISTS => punches,
        WeaponStyle.SPEAR => thrusts,
        WeaponStyle.BOW => draws,
        WeaponStyle.STAFF => charges,
        _ => swings,
    };

    /// <summary>For a skill that needs no swing or shot, such as a heal.</summary>
    public static StringName SkillOf(WeaponStyle style) => style == WeaponStyle.STAFF ? cast : Block;

    /// <summary>What follows when the shot leaves the weapon.</summary>
    public static StringName ShotOf(WeaponStyle style) => style == WeaponStyle.BOW ? loose : cast;
}
