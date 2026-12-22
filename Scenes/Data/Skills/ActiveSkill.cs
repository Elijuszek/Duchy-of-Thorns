using System.Collections.Generic;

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
    /// <summary>Of the ring on the ground that shows its reach.</summary>
    [Export] public Color EffectColor { get; set; } = Colors.White;

    public sealed override IEnumerable<(string Name, string Value)> EffectsAt(int level) =>
    [
        .. base.EffectsAt(level),
        .. UseAt(level),
        ("Mana", StatText.Number(ManaCost)),
        ("Cooldown", StatText.Seconds(Cooldown)),
    ];

    /// <summary>What using it does at a level, in the same form as <see cref="SkillInfo.EffectsAt"/>.</summary>
    protected abstract IEnumerable<(string Name, string Value)> UseAt(int level);

    /// <summary>False when using it now would be a waste, so the player attacks as normal.</summary>
    public virtual bool IsUseful(Player player, int level) => true;

    /// <summary>Does what the skill does, from level 1. Not called for a <see cref="ShotSkill"/>.</summary>
    public abstract void Use(Player player, int level);
}
