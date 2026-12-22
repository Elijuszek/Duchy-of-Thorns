namespace DuchyOfThorns;

/// <summary>
/// A skill the player selects in the panel and uses by attacking. Each kind of effect is a class of its own, so a new skill is
/// usually only a resource file. <see cref="PlayerSkills"/> takes care of mana and cooldowns.
/// </summary>
[GlobalClass]
public abstract partial class ActiveSkill : SkillInfo
{
    [Export] public float ManaCost { get; set; }
    /// <summary>Seconds before it can be used again.</summary>
    [Export] public float Cooldown { get; set; } = 10;
    /// <summary>The class level that teaches it. It gains a level every <see cref="LevelsPerRank"/> class levels.</summary>
    [Export] public int UnlockLevel { get; set; } = 1;
    /// <summary>For a skill that every class has: the class with the highest level counts, not the one in use.</summary>
    [Export] public bool IsUniversal { get; set; }
    /// <summary>Of the ring on the ground that shows its reach.</summary>
    [Export] public Color EffectColor { get; set; } = Colors.White;

    private const int LevelsPerRank = 3;

    /// <summary>The skill level that comes with a class level; 0 when it isn't learned yet.</summary>
    public int LevelAt(int classLevel) =>
        classLevel < UnlockLevel ? 0 : Math.Min(1 + (classLevel - UnlockLevel) / LevelsPerRank, MaxLevel);

    /// <summary>False when using it now would be a waste, so the player attacks as normal.</summary>
    public virtual bool IsUseful(Player player, int level) => true;

    /// <summary>Does what the skill does, from level 1. Not called for a <see cref="ShotSkill"/>.</summary>
    public abstract void Use(Player player, int level);
}
